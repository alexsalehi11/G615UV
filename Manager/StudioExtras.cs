// Boot Studio 5.1. All palette, named theme, and playback controls stay in Windows.
namespace G615Studio {
 using System.Windows.Input;
 using System.Windows.Controls.Primitives;
 using System.Text.RegularExpressions;
 using Path=System.IO.Path;
 public sealed partial class StudioEditor {
    readonly Dictionary<string,Button> modeButtons=new();
    static readonly string[] mixNames={"Start","End","Accent","Glow","Base"};
    static readonly string[] mixFields={"ProgressA","ProgressB","Accent","OuterGlow","Night"};
    readonly List<Button> mixCounts=new();
    readonly List<Button> mixButtons=new();
    readonly List<Border> mixChips=new();
    string[] mixColors,mixOriginal;
    int mixIndex=0,mixCount=3;
    UniformGrid colorCells;
    TextBox nameField;
    TextBlock libraryStatus;
    StackPanel savedList;
    Button saveNamed,undoDelete;
    string undidName="",pendingName="";
    readonly Dictionary<string,string> savedDesigns=new(StringComparer.OrdinalIgnoreCase);
    bool InLibrary=>index<snapshots.Count && savedDesigns.TryGetValue(Theme.Name,out var snapshot) && snapshot==snapshots[index];
    string undoDesign;
    void SetLibraryStatus(){
        if(!edited)Status(currentInfo,online?"Apply to boot saves the design and timing. Voltage offsets and the EFI program stay unchanged.":"Local editing only. Open the manager as administrator to update the boot screen.");
        else if(InLibrary)Status("Saved in My themes",TimingChanged?"The design is saved. Save locally or apply to boot to keep the new duration.":"Your saved theme is in the library. Apply to boot to use it at startup.");
        else Status("Preview changes",online?"Save a named theme in Mix or apply these changes to boot.":"Save a named theme in Mix or save locally. Boot files will stay unchanged.");
    }
    byte[] undidBytes;
    static readonly StringComparer CI=StringComparer.OrdinalIgnoreCase;
    const int MaxPresetBytes=28000000;
    string LibraryDirectory=>Path.Combine(folder,"Themes","Custom");
    static UniformGrid Row(int n,double h)=>new UniformGrid{Columns=n,Rows=1,Height=h};
    static void Highlight(Button b,bool selected){
        b.BorderBrush=Paint(selected?"#64E6D2":"#2A3950");
        b.Background=Paint(selected?"#183B42":"#131F31");
        b.Foreground=Paint(selected?blue:"#C0CEE1");
    }
    void BuildTimingModes(){
        var area=W<UniformGrid>("PlaybackModes");
        foreach(string key in new[]{"Instant","Standard","Extended","ExtendedPlus","ExtendedPlusPlus"}){
            var label=key switch{"Standard"=>"Normal","ExtendedPlus"=>"Extended+","ExtendedPlusPlus"=>"Extended++",_=>key};
            var hint=key switch{"Instant"=>"No intentional delay","Standard"=>"1.65 seconds","Extended"=>"4 seconds","ExtendedPlus"=>"6 seconds",_=>"8 seconds"};
            var b=Bttn(label,()=>Guard(()=>SetTiming(key)));
            b.Name="Timing"+key;b.FontSize=12;b.MinHeight=27;b.Padding=new Thickness(1,1,1,1);
            b.ToolTip=label+"  ·  "+hint+". Preview here, then use Apply to boot to publish.";
            modeButtons[key]=b;area.Children.Add(b);
        }
        RefreshTimingModes();
    }
    void RefreshTimingModes(){
        string selected=Theme.DisplayMode(speed);
        foreach(var pair in modeButtons)Highlight(pair.Value,pair.Key==selected);
    }
    public void SetTiming(string value){
        if(busy||ignore)return;
        string next=value switch{"Normal"=>"Standard","Extended+"=>"ExtendedPlus","Extended++"=>"ExtendedPlusPlus",_=>value};
        if(next==Theme.DisplayMode(speed))return;
        bool playing=playwatch.IsRunning;
        speed=Theme.ChooseDuration(next);Pause();
        Remember("Boot duration",true);
        if(Tab=="Motion")Switch("Motion");
        renderTimer.Stop();RefreshPreview();
        if(playing)Play();
    }
    static string MixColor(string from,string to,double t){
        Color a=Artist.Parse(from),b=Artist.Parse(to);
        byte channel(byte x,byte y)=>(byte)Math.Clamp(Math.Round(x+(y-x)*t),0,255);
        return Hex(Color.FromRgb(channel(a.R,b.R),channel(a.G,b.G),channel(a.B,b.B)));
    }
    static double Luminance(string color){
        Color v=Artist.Parse(color);
        double lin(double b){double u=b/255.0;return u<=.04045?u/12.92:Math.Pow((u+.055)/1.055,2.4);}
        return .2126*lin(v.R)+.7152*lin(v.G)+.0722*lin(v.B);
    }
    static string Legible(string color,string fill,double ratio){
        double bg=Luminance(fill);
        string ink=bg>.179?"#000000":"#FFFFFF";
        for(int k=0;k<=24;k++){
            string sample=k==0?color:MixColor(color,ink,k/24.0);
            double level=Luminance(sample);
            if((Math.Max(bg,level)+.05)/(Math.Min(bg,level)+.05)>=ratio)return sample;
        }
        return ink;
    }
    // Derive every channel from the chosen swatches, never from the last
    // generated result. Repeated drags and pasting the same palette are stable.
    public static Dictionary<string,string> GeneratePalette(string[] input){
        if(input==null||input.Length<3||input.Length>5||input.Any(c=>c==null||!Regex.IsMatch(c,@"\A#[0-9a-fA-F]{6}\z")))
            throw new ArgumentException("Pick three, four or five hex colors.");
        string[] colors=input.Select(c=>c.ToUpperInvariant()).ToArray();
        string a=colors[0],b=colors[1],accent=colors[2];
        string glow=colors.Length>3?colors[3]:MixColor(a,b,.36);
        string night=colors.Length>4?colors[4]:MixColor("#01040A",a,.055);
        bool light=Luminance(night)>.23;
        string ink=light?"#050C1C":"#F4FAFF",anchor=light?"#F8FBFF":"#06101C";
        string surface=MixColor(MixColor(night,anchor,.37),glow,.07);
        string Text(string color,double threshold=4.8)=>Legible(color,surface,threshold);
        var p=new Dictionary<string,string>{
            ["Night"]=night,["Deep"]=MixColor(night,a,.13),["Aurora"]=b,["Iris"]=a,
            ["Horizon"]=MixColor(a,accent,.25),["Surface"]=surface,["Rim"]=Text(b,3.1),
            ["Rule"]=MixColor(surface,Text(a,5),.62),["Ink"]=Text(ink,7),["Muted"]=Text(MixColor(surface,ink,.65)),
            ["Brand"]=Text(MixColor(ink,b,.10),6),["LogoA"]=Text(b,3.1),["LogoB"]=Text(a,3.1),
            ["P"]=Text(b),["E"]=Text(a),["Cache"]=Text(accent),
            ["Request"]=Text(MixColor(ink,b,.23),5),["Readback"]=Text(ink,7),
            ["Waiting"]=Text(MixColor(surface,ink,.54),4.6),
            ["Accepted"]=Text(MixColor(a,b,.20)),["Passed"]=Text(MixColor(b,accent,.23),5.25),
            ["Focus"]=Text(a,3),["ProgressA"]=a,["ProgressB"]=b,
            ["Track"]=MixColor(surface,Text(a,4),.26),["Number"]=Text(MixColor(ink,b,.05),7),
            ["OuterGlow"]=glow,["BarA"]=a,["BarB"]=b,["Footer"]=Text(MixColor(ink,glow,.23),5),
            ["Accent"]=accent
        };
        return p;
    }
    // A pasted list is read only when the user clicks Paste palette.
    public static string[] ParsePalette(string source){
        if(string.IsNullOrWhiteSpace(source)||source.Length>512)throw new ArgumentException("Paste three to five colors, e.g. #FF7000 #FFAA28 #28DEFF.");
        var parts=Regex.Split(source.Trim(),@"[\s,;|/]+");
        if(parts.Length<3||parts.Length>5||parts.Any(c=>!Regex.IsMatch(c,@"\A#?[0-9A-Fa-f]{6}\z")))
            throw new ArgumentException("Use 3–5 six-digit hex colors separated by commas or spaces.");
        return parts.Select(c=>"#"+c.TrimStart('#').ToUpperInvariant()).ToArray();
    }
    void ApplyMix(string action,bool distinct=false){
        string[] stops=mixColors.Take(mixCount).ToArray();
        Theme.Colors=GeneratePalette(stops);Theme.MixStops=stops;
        if(Theme.Name!="Custom"){Theme.Name="Custom";BuildPalettes();}
        Remember(action,distinct);
    }
    void ChangeMixColor(string value,bool drag){
        if(ignore||busy||filling)return;
        mixColors[mixIndex]=Hex(Artist.Parse(value));
        mixChips[mixIndex].Background=Paint(mixColors[mixIndex]);
        mixButtons[mixIndex].ToolTip=mixNames[mixIndex]+"   "+mixColors[mixIndex];
        ApplyMix("Mix "+mixIndex);ReadColor(!drag);
    }
    public void PastePalette(string text){
        var swatches=ParsePalette(text);
        if(Tab!="Mix")Switch("Mix");
        Array.Copy(swatches,mixColors,swatches.Length);
        mixCount=swatches.Length;mixIndex=0;
        Array.Copy(mixColors,mixOriginal,mixColors.Length);
        ApplyMix("Paste palette",true);DrawMixColors();
    }
    void SetMixCount(int count){
        if(ignore||busy||count==mixCount)return;
        mixCount=count;mixIndex=Math.Min(mixIndex,count-1);
        ApplyMix("Palette size",true);DrawMixColors();
    }
    void DrawMixColors(){
        colorCells.Children.Clear();colorCells.Columns=mixCount;
        mixButtons.Clear();mixChips.Clear();
        for(int i=0;i<mixCounts.Count;i++)Highlight(mixCounts[i],i+3==mixCount);
        for(int i=0;i<mixCount;i++){
            int slot=i;
            var b=Bttn("",()=>{
                mixIndex=slot;
                for(int j=0;j<mixButtons.Count;j++)Highlight(mixButtons[j],j==slot);
                ReadColor(true);
            });
            b.Name="Mix"+mixNames[i];b.ToolTip=mixNames[i]+"   "+mixColors[i];b.Padding=new Thickness(2);
            var content=new StackPanel();
            var chip=Block(null,mixColors[i],3,0);
            chip.Width=mixCount==3?98:mixCount==4?68:50;chip.Height=24;
            var name=Note(mixNames[i],11.5,plain,true);name.Margin=new Thickness(0,3,0,0);
            name.HorizontalAlignment=HorizontalAlignment.Center;content.Children.Add(chip);content.Children.Add(name);
            b.Content=content;Highlight(b,i==mixIndex);mixButtons.Add(b);mixChips.Add(chip);colorCells.Children.Add(b);
        }
        ReadColor(true);
    }
    void MixPanel(){
        mixColors=mixFields.Select(k=>Theme.Colors[k]).ToArray();
        mixCount=Theme.MixStops?.Length??3;
        if(Theme.MixStops!=null)Array.Copy(Theme.MixStops,mixColors,mixCount);
        mixOriginal=(string[])mixColors.Clone();
        mixIndex=Math.Min(mixIndex,mixCount-1);
        var head=new DockPanel{Height=36,Margin=new Thickness(0,0,0,4)};
        var counts=Row(3,36);counts.Width=145;
        mixCounts.Clear();
        for(int i=3;i<=5;i++){
            int count=i;var b=Bttn(i.ToString(),()=>SetMixCount(count));
            b.Padding=new Thickness(0);b.MinHeight=26;b.Name="Count"+i;b.ToolTip="Build a "+i+"-color palette";
            mixCounts.Add(b);counts.Children.Add(b);
        }
        DockPanel.SetDock(counts,Dock.Right);head.Children.Add(counts);head.Children.Add(Note("Quick theme",17,plain,true));
        body.Children.Add(head);
        Explain("Choose 3–5 colors. The rest of the palette follows as you edit.");
        colorCells=Row(mixCount,62);colorCells.Margin=new Thickness(-2,0,-2,8);
        body.Children.Add(colorCells);ColorPicker(true);DrawMixColors();
        var actions=Row(2,40);actions.Margin=new Thickness(-2,1,-2,0);
        var swap=Bttn("Swap start and end",()=>{
            (mixColors[0],mixColors[1])=(mixColors[1],mixColors[0]);ApplyMix("Swap",true);DrawMixColors();
        });swap.Padding=new Thickness(2);swap.Name="SwapEnds";
        var paste=Bttn("Paste palette",()=>Guard(()=>PastePalette(Clipboard.GetText())));
        paste.ToolTip="Copy three to five hex codes, e.g. #FF6700 #FFB536 #36DCFF";
        paste.Padding=new Thickness(2);paste.Name="PastePalette";
        actions.Children.Add(swap);actions.Children.Add(paste);body.Children.Add(actions);
        Hair();LibraryPanel();
    }
    // The library only owns regular, direct children of Themes\Custom.
    // Installed presets, the active JSON, and imported originals are never deletion targets.
    static string ValidName(string raw){
        string name=(raw??"").Trim().Normalize(NormalizationForm.FormC);
        if(!Regex.IsMatch(name,@"\A[\p{L}\p{Nd}][\p{L}\p{M}\p{Nd} _()+-]{0,35}\z")||
           Regex.IsMatch(name,@"\A(?:CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))
            throw new ArgumentException("Use 1–36 letters, numbers, spaces, +, _, - or parentheses. Start with a letter or number.");
        if(Design.Styles.Contains(name,CI)||CI.Equals(name,"Aurora")||CI.Equals(name,"Custom"))
            throw new ArgumentException("This name is reserved. Choose another name for your design.");
        return name;
    }
    static void CheckPlain(string item){
        if((File.GetAttributes(item)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked library paths are not supported.");
    }
    void CheckLibrary(bool create){
        foreach(var path in new[]{folder,Path.Combine(folder,"Themes"),LibraryDirectory}){
            if(!Directory.Exists(path)){
                if(!create)return;
                Directory.CreateDirectory(path);
            }
            CheckPlain(path);
        }
    }
    string LibraryFile(string key){
        string name=ValidName(key);
        string path=Path.GetFullPath(Path.Combine(LibraryDirectory,name+".g615theme"));
        if(!CI.Equals(Path.GetDirectoryName(path),Path.GetFullPath(LibraryDirectory)))
            throw new IOException("Invalid library location.");
        if(File.Exists(path))CheckPlain(path);
        return path;
    }
    static byte[] ThemeBytes(string file){
        CheckPlain(file);
        if(new FileInfo(file).Length>MaxPresetBytes)throw new IOException("This preset is too large.");
        return File.ReadAllBytes(file);
    }
    static string CheckState(string file)=>File.Exists(file)?Package.Hash(ThemeBytes(file)):"";
    static void PutPreset(string path,byte[] bytes,string expected){
        if(bytes.Length==0||bytes.Length>MaxPresetBytes)throw new IOException("Invalid preset size.");
        string temp=Path.Combine(Path.GetDirectoryName(path),Guid.NewGuid().ToString("N")+".new");
        bool created=false;
        try{
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                created=true;stream.Write(bytes,0,bytes.Length);stream.Flush(true);
            }
            if(CheckState(temp)!=Package.Hash(bytes))throw new IOException("Could not verify the saved preset.");
            if(CheckState(path)!=expected)throw new IOException("This theme changed. Reopen My themes and try again.");
            File.Move(temp,path,expected!="");created=false;
        }finally{if(created&&File.Exists(temp))File.Delete(temp);}
    }
    void SaveEntry(string name,string expected){
        name=ValidName(name);CheckLibrary(true);
        var copy=Design.FromJson(Theme.Json());copy.Name=name;copy.Validate();
        string path=LibraryFile(name);
        PutPreset(path,new UTF8Encoding(false).GetBytes(copy.Json()),expected);
        pendingName=name;if(nameField!=null)nameField.Text=name;
        Theme.Name=name;Remember("Save named theme",true);
        savedDesigns[name]=snapshots[index];
        renderTimer.Stop();BuildPalettes();RefreshPreview();
        if(Tab=="Mix"){RefreshLibrary();LibraryNotice(name+" saved. Apply to boot to use it at startup.");}
    }
    void SaveNamed(){
        string name=ValidName(nameField.Text);CheckLibrary(false);
        string prior=CheckState(LibraryFile(name));
        if(prior!="" && MessageBox.Show(Window,"Replace the saved theme “"+name+"” with the current design?","Update theme",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        SaveEntry(name,prior);
    }
    void LoadEntry(string key){
        CheckLibrary(false);
        string path=LibraryFile(key);
        if(!File.Exists(path))throw new FileNotFoundException("This theme has been moved. Reopen My themes.");
        var next=Design.FromJson(Encoding.UTF8.GetString(ThemeBytes(path)).TrimStart('\uFEFF'));
        _=new Artist(next,offsets,640);
        next.Name=ValidName(key);pendingName=next.Name;
        Theme=next;Remember("Load named theme",true);savedDesigns[key]=snapshots[index];Rebuild();
        LibraryNotice(key+" loaded for preview.");
    }
    void RemoveEntry(string name,string expected){
        CheckLibrary(false);
        string path=LibraryFile(name);
        var original=ThemeBytes(path);
        if(Package.Hash(original)!=expected)throw new IOException("The saved theme changed. Reopen My themes first.");
        File.Delete(path);
        undidName=name;undidBytes=original;
        savedDesigns.Remove(name,out undoDesign);
        SetLibraryStatus();
        if(CI.Equals(pendingName,name))nameField.Text="";
        RefreshLibrary();LibraryNotice(name+" removed. The active boot theme is unchanged.");
    }
    void DeleteNamed(string name){
        CheckLibrary(false);string path=LibraryFile(name);
        string state=CheckState(path);
        if(state=="")throw new IOException("This theme is no longer in the library.");
        if(MessageBox.Show(Window,"Delete “"+name+"” from My themes? Your active boot design stays in place.","Delete saved theme",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes)
            RemoveEntry(name,state);
    }
    void UndoRemove(){
        if(undidBytes==null)return;
        CheckLibrary(true);
        string path=LibraryFile(undidName);
        if(File.Exists(path))throw new IOException("A theme already uses that name. No file was replaced.");
        PutPreset(path,undidBytes,"");
        string restored=undidName;undidBytes=null;undidName="";
        if(undoDesign!=null)savedDesigns[restored]=undoDesign;
        undoDesign=null;SetLibraryStatus();
        RefreshLibrary();LibraryNotice(restored+" restored.");
    }
    void ShowThemes(){
        if(Tab!="Mix")Switch("Mix");else RefreshLibrary();
        nameField.BringIntoView();nameField.Focus();nameField.SelectAll();
    }
    void LibraryNotice(string text,bool error=false){
        if(libraryStatus==null)return;
        libraryStatus.Text=text;libraryStatus.Foreground=Paint(error?"#FFA874":dim);
    }
    void RefreshLibrary(){
        if(savedList==null)return;
        savedList.Children.Clear();
        undoDelete.Visibility=undidBytes==null?Visibility.Collapsed:Visibility.Visible;
        try{
            CheckLibrary(false);
            if(Directory.Exists(LibraryDirectory)){
                foreach(string path in Directory.EnumerateFiles(LibraryDirectory,"*.g615theme",SearchOption.TopDirectoryOnly)
                                                        .OrderByDescending(File.GetLastWriteTimeUtc)){
                    string name=Path.GetFileNameWithoutExtension(path);
                    try{if(!CI.Equals(path,LibraryFile(name)))continue;}
                    catch(ArgumentException){continue;}catch(IOException){continue;}
                    var row=new DockPanel{Height=41,Margin=new Thickness(0,0,0,3)};
                    var del=Bttn("Delete",()=>Guard(()=>DeleteNamed(name)));
                    del.FontSize=11.5;del.Foreground=Paint("#FFAF9A");del.Padding=new Thickness(5,0,5,0);
                    del.Width=62;del.Background=Paint("#201B29");del.BorderBrush=Paint("#463443");
                    del.ToolTip="Delete "+name;DockPanel.SetDock(del,Dock.Right);row.Children.Add(del);
                    var load=Bttn("",()=>Guard(()=>LoadEntry(name)));
                    load.Padding=new Thickness(6,0,6,0);load.ToolTip="Load "+name;
                    var info=new DockPanel{Width=238};
                    var samples=new StackPanel{Orientation=Orientation.Horizontal,Width=62,VerticalAlignment=VerticalAlignment.Center};
                    try{
                        if(new FileInfo(path).Length<131072){
                            var data=Design.Read(path);var keys=new[]{"ProgressA","ProgressB","Accent"};
                            foreach(string key in keys){
                                var chip=Block(null,data.Colors[key],2,0);
                                chip.Width=16;chip.Height=16;chip.Margin=new Thickness(0,0,2,0);samples.Children.Add(chip);
                            }
                        }else samples.Children.Add(Note("ART",11,dim,true));
                    }catch{samples.Children.Add(Note("FILE",11,dim,true));}
                    DockPanel.SetDock(samples,Dock.Left);info.Children.Add(samples);
                    var caption=Note(name,12.5,plain,true);caption.TextWrapping=TextWrapping.NoWrap;caption.TextTrimming=TextTrimming.CharacterEllipsis;
                    info.Children.Add(caption);load.Content=info;row.Children.Add(load);savedList.Children.Add(row);
                }
            }
            if(savedList.Children.Count==0){
                var empty=Note("Saved palettes and complete themes will appear here.",12,dim);
                empty.TextAlignment=TextAlignment.Center;
                savedList.Children.Add(Block(empty,"#0D1726",7,12));
            }
        }catch(Exception e){LibraryNotice(e.Message,true);}
    }
    void LibraryPanel(){
        var header=new DockPanel{Height=35,Margin=new Thickness(0,5,0,4)};
        undoDelete=Bttn("Undo delete",()=>Guard(UndoRemove));undoDelete.Name="UndoDelete";
        undoDelete.FontSize=11.5;undoDelete.MinHeight=25;undoDelete.Padding=new Thickness(8,0,8,0);
        DockPanel.SetDock(undoDelete,Dock.Right);header.Children.Add(undoDelete);header.Children.Add(Note("My themes",16,plain,true));
        body.Children.Add(header);
        var form=new DockPanel{Height=44};
        saveNamed=Bttn("Save theme",()=>{try{SaveNamed();}catch(Exception e){LibraryNotice(e.Message,true);}});
        saveNamed.Name="SaveNamed";saveNamed.Padding=new Thickness(10,0,10,0);
        saveNamed.Background=Paint("#19423F");saveNamed.Foreground=Paint("#8BFBE1");saveNamed.BorderBrush=Paint("#32776E");
        DockPanel.SetDock(saveNamed,Dock.Right);form.Children.Add(saveNamed);
        if(pendingName=="" && !CI.Equals(Theme.Name,"Custom") && !Design.Styles.Contains(Theme.Name,CI) && !CI.Equals(Theme.Name,"Aurora"))pendingName=Theme.Name;
        nameField=new TextBox{Name="ThemeName",Text=pendingName,ToolTip="Type a name to save your complete design",FontSize=13,MaxLength=36,Margin=new Thickness(0,3,6,3),VerticalContentAlignment=VerticalAlignment.Center}; 
        SelectText(nameField);
        nameField.TextChanged+=(s,e)=>pendingName=nameField.Text;
        nameField.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;saveNamed.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}};
        form.Children.Add(nameField);body.Children.Add(form);
        libraryStatus=Note("Name your design and save it without changing startup.",12,dim);
        libraryStatus.Margin=new Thickness(0,4,0,10);body.Children.Add(libraryStatus);
        savedList=new StackPanel();
        body.Children.Add(savedList);RefreshLibrary();
    }
 }
}
