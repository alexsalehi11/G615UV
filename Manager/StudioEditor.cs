
namespace G615Studio {
 using System.Windows.Input;
 using System.Windows.Threading;
 using System.Windows.Shapes;
 using Microsoft.Win32;
 using Path=System.IO.Path;
 public sealed partial class StudioEditor {
    public readonly Window Window;
    public Design Theme {get;private set;}
    public string Outcome {get;private set;}="";
    public byte[] Built {get;private set;}
    readonly string folder;
    readonly string seed;
    readonly int[] offsets;
    string speed;
    readonly string initialSpeed;
    readonly int originalMs;
    public string Timing=>speed;
    public bool TimingChanged=>speed!=initialSpeed || originalMs!=Theme.Timing(Package.Speed(speed));
    public string DisplayMode=>Theme.DisplayMode(speed);
    void UseLook(Design next){
        string selected=DisplayMode;
        if(selected=="ExtendedPlus"||selected=="ExtendedPlusPlus")speed=next.ChooseDuration(selected);
        Theme=next;
    }
    readonly bool online;
    const string blue="#79E8D5",plain="#E3ECF8",dim="#9FB2CA";
    readonly StackPanel body;
    readonly Image preview;
    readonly Slider seek;
    readonly DispatcherTimer renderTimer=new DispatcherTimer(DispatcherPriority.Background);
    TimeSpan lastPaint=TimeSpan.MinValue;
    int shownStage=-1;
    double shownFraction;
    readonly Stopwatch playwatch=new Stopwatch();
    double playBase;
    bool resume;
    readonly Dictionary<string,Button> tabs=new Dictionary<string,Button>();
    readonly List<string> snapshots=new List<string>();
    readonly Dictionary<string,string> assets=new Dictionary<string,string>();
    readonly Dictionary<string,Button> paints=new Dictionary<string,Button>();
    readonly Dictionary<string,Border> chips=new Dictionary<string,Border>();
    static readonly string[] tabKeys={"Mix","Colors","Layout","Type","Motion","Art"};
    public string Tab {get;private set;}="Mix";
    public string SelectedLayer {get;private set;}="Table";
    public string SelectedColor {get;private set;}="ProgressB";
    int index=0;
    bool busy,ready,ignore,forceExit,dragging,edited;
    DateTime lastEvent;
    string lastName="";
    Point anchor;
    double origX,origY;
    Artist render;
    int[] times;
    string currentInfo;
    T W<T>(string name) where T:FrameworkElement => (T)Window.FindName(name);
    static SolidColorBrush Paint(string hex){
        var br=new SolidColorBrush(Artist.Parse(hex));br.Freeze();return br;
    }
    static string Hex(Color c)=>String.Format("#{0:X2}{1:X2}{2:X2}",c.R,c.G,c.B);
    static TextBlock Note(string text,double size=13,string color=plain,bool bold=false){
        return new TextBlock{Text=text,FontSize=size,Foreground=Paint(color),VerticalAlignment=VerticalAlignment.Center,
          TextWrapping=TextWrapping.Wrap,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal};
    }
    static Button Bttn(string content,Action handler){
        var b=new Button{Content=content,Margin=new Thickness(2,3,2,3)};
        b.Click+=(s,e)=>handler();
        return b;
    }
    static Border Block(UIElement content,string fill="#0B1522",double r=9,double padding=10){
        return new Border{Background=Paint(fill),Child=content,CornerRadius=new CornerRadius(r),Padding=new Thickness(padding)};
    }
    void Title(string value,bool inset=true){
        var n=Note(value,15,plain,true);n.Margin=new Thickness(0,inset?18:1,0,7);
        body.Children.Add(n);
    }
    void Explain(string text){
        var n=Note(text,12.3,dim);n.LineHeight=18;
        n.Margin=new Thickness(0,0,1,9);body.Children.Add(n);
    }
    void Hair(){body.Children.Add(new Border{Background=Paint("#2B394D"),Height=1,Margin=new Thickness(0,14,0,0)});}
    void Bind(string name,Action action){W<Button>(name).Click+=(s,e)=>Guard(action);}
    void Guard(Action fn){try{fn();}catch(Exception ex){Warn(ex.Message);}}
    void Warn(string msg){
        W<TextBlock>("Status").Text="Check the design";
        W<TextBlock>("Status").Foreground=Paint("#FFC38D");
        W<TextBlock>("SubStatus").Text=msg;
        W<TextBlock>("SubStatus").ToolTip=msg;
    }
    void Status(string title,string detail){
        W<TextBlock>("Status").Text=title;
        W<TextBlock>("Status").Foreground=Paint(plain);
        W<TextBlock>("SubStatus").Text=detail;
        W<TextBlock>("SubStatus").ToolTip=detail;
    }
    public StudioEditor(string directory, Design original,int[] config,string speedName,bool canCommit,string summary){
        folder=directory;
        Theme=Design.FromJson(original.Json());
        offsets=(int[])config.Clone();speed=initialSpeed=speedName;
        originalMs=Theme.Timing(Package.Speed(speedName));
        online=canCommit;currentInfo=summary;
        var xml=File.ReadAllText(Path.Combine(folder,"Manager","Studio.xaml"),Encoding.UTF8);
        Window=(Window)System.Windows.Markup.XamlReader.Parse(xml);
        var area=SystemParameters.WorkArea;
        double factor=Math.Min(1,Math.Min((area.Width-12)/1292,(area.Height-12)/934));
        Window.Width=Math.Floor(1292*factor);Window.Height=Math.Floor(934*factor);
        body=W<StackPanel>("Inspector");preview=W<Image>("Preview");seek=W<Slider>("Scrub");
        W<Button>("Apply").IsEnabled=online;
        W<TextBlock>("PreviewNote").Text="Simulated";
        W<TextBlock>("PreviewNote").ToolTip=online?"Sample replies using current EFI offsets":"Sample replies using local offsets";
        BuildTimingModes();
        W<Grid>("DragZone").MouseLeftButtonDown+=(s,e)=>{
            if(!busy && e.LeftButton==MouseButtonState.Pressed){try{Window.DragMove();}catch(InvalidOperationException){}}
        };
        Window.Closing+=(s,e)=>{
            if(busy){e.Cancel=true;return;}
            if(forceExit||string.IsNullOrEmpty(Outcome)==false || !edited || (InLibrary && !TimingChanged))return;
            if(MessageBox.Show(Window,InLibrary?"Leave the saved design in My themes and discard the timing change?":"Leave the designer and discard unsaved preview changes?","Leave boot designer",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)e.Cancel=true;
        };
        Window.Closed+=(s,e)=>{renderTimer.Stop();CompositionTarget.Rendering-=PaintFrame;playwatch.Reset();};
        Window.PreviewKeyDown+=(s,e)=>{
            if(busy){e.Handled=true;return;}
            if(e.Key==Key.Escape){
                if(W<Border>("Lightbox").IsVisible)CloseLarge();
                else if(playwatch.IsRunning)Pause();else Window.Close();
                e.Handled=true;
            }else if((Keyboard.Modifiers&ModifierKeys.Control)!=0 && !(Keyboard.FocusedElement is TextBox)){
                if(e.Key==Key.Z){Restore(index-1);e.Handled=true;}
                if(e.Key==Key.Y){Restore(index+1);e.Handled=true;}
            }
        };
        Bind("CloseWindow",()=>Window.Close());
        Bind("Discard",()=>Window.Close());
        Bind("Undo",()=>Restore(index-1));Bind("Redo",()=>Restore(index+1));
        Bind("Reset",()=>{pendingName="";Theme=new Design();Remember("Reset",true);Rebuild();});
        Bind("Save",()=>{Theme.Validate();Outcome="Save";Window.Close();});
        Bind("Apply",()=>BeginCommit());
        Bind("Export",ShowThemes);Bind("Import",Import);
        Bind("Full",OpenLarge);
        W<Border>("Lightbox").MouseLeftButtonDown+=(s,e)=>CloseLarge();
        Bind("Play",()=>{if(playwatch.IsRunning)Pause(true);else Play();});
        seek.PreviewMouseLeftButtonDown+=(s,e)=>Pause();
        seek.ValueChanged+=(s,e)=>{if(!ignore && ready&&!busy){
            Pause();
            double value=e.NewValue;
            int stage=(int)Math.Ceiling(value);
            double u=stage==0?1:value-stage+1;
            Show(stage,u);
            if(value>0 && value<29){
                int[] schedule=Package.Schedule(Theme,Package.Speed(speed));
                playBase=schedule.Take(stage).Sum()+schedule[stage]*u;
                resume=true;W<Button>("Play").Content="▶  Resume";
            }
        }};
        renderTimer.Interval=TimeSpan.FromMilliseconds(48);
        renderTimer.Tick+=(s,e)=>{renderTimer.Stop();RefreshPreview();};
        var canvas=W<Grid>("Canvas");
        canvas.MouseLeftButtonDown+=StartDrag;
        canvas.MouseMove+=MoveLayer;
        canvas.MouseLeftButtonUp+=(s,e)=>FinishDrag();
        canvas.LostMouseCapture+=(s,e)=>{if(dragging)FinishDrag();};
        foreach(var k in tabKeys){
            var button=Bttn(k,()=>Switch(k));
            button.Padding=new Thickness(1,6,1,6);button.FontSize=12;
            button.Name="Tab"+k;tabs.Add(k,button);
            W<System.Windows.Controls.Primitives.UniformGrid>("Tabs").Children.Add(button);
        }
        seed=Encode();
        snapshots.Add(seed);
        ready=true;
        Rebuild();
    }
    internal string Encode(){
        string a=Theme.Wallpaper,b=Theme.LogoPng;
        string Store(string s){
            if(s.Length==0)return "";
            foreach(var item in assets)if(Object.ReferenceEquals(s,item.Value))return item.Key;
            string code=Package.Hash(Encoding.ASCII.GetBytes(s));
            assets[code]=s;return code;
        }
        try{Theme.Wallpaper=Store(a);Theme.LogoPng=Store(b);return speed+"\n"+Theme.Json();}
        finally{Theme.Wallpaper=a;Theme.LogoPng=b;}
    }
    void Restore(int i){
        if(i<0||i>=snapshots.Count || busy)return;
        int split=snapshots[i].IndexOf('\n');
        speed=snapshots[i].Substring(0,split);
        var d=Design.FromJson(snapshots[i].Substring(split+1));
        if(d.Wallpaper.Length>0)d.Wallpaper=assets[d.Wallpaper];
        if(d.LogoPng.Length>0)d.LogoPng=assets[d.LogoPng];
        Theme=d;index=i;lastName="";edited=snapshots[i]!=seed;
        Rebuild();
    }
    public void Remember(string name,bool distinct=false){
        if(ignore||busy||!ready)return;
        Pause();
        string snap=Encode();
        if(snap!=snapshots[index]){
            if(index+1<snapshots.Count)snapshots.RemoveRange(index+1,snapshots.Count-index-1);
            if(!distinct && index>0 && lastName==name && (DateTime.UtcNow-lastEvent).TotalMilliseconds<550)snapshots[index]=snap;
            else{snapshots.Add(snap);index++;}
            if(snapshots.Count>70){snapshots.RemoveAt(0);index--;}
            lastName=distinct?"":name;lastEvent=DateTime.UtcNow;
        }
        edited=snap!=seed;
        QueueRefresh();
    }
    void Rebuild(){
        Pause();renderTimer.Stop();BuildPalettes();Switch(Tab);RefreshPreview();
    }
    void Import(){
        var dialog=new OpenFileDialog{Title="Open design preset",InitialDirectory=Path.Combine(folder,"Themes"),Filter="G615UV themes|*.g615theme;*.json"};
        if(dialog.ShowDialog(Window)!=true)return;
        var next=Design.Read(dialog.FileName);
        _=new Artist(next,offsets,640);
        pendingName="";Theme=next;Remember("Open",true);Rebuild();
    }
    public void QueueRefresh(){if(!renderTimer.IsEnabled)renderTimer.Start();}
    public void RefreshPreview(){
        if(!ready||busy)return;
        try{
            render=new Artist(Theme,offsets,1280);
            bool eclipse=Theme.WordmarkStyle=="Eclipse";
            W<Canvas>("StudioEmblem").Visibility=eclipse?Visibility.Collapsed:Visibility.Visible;
            var solar=W<Image>("SolarEmblem");solar.Visibility=eclipse?Visibility.Visible:Visibility.Collapsed;
            if(eclipse)solar.Source=EclipseIcon.Create(Theme);
            double at=seek.Value;
            // Finishing on an intentional black frame must never make
            // the next palette change look like an empty design.
            if(at>=28.99 && Totality.Enabled(Theme) && !playwatch.IsRunning)at=19;
            int stage=(int)Math.Ceiling(at);
            Show(stage,stage==0?1:at-stage+1);
            int ms=Theme.Timing(Package.Speed(speed));
            RefreshTimingModes();
            W<TextBlock>("Resolution").Text=Theme.Width+" × "+Theme.Width*5/8+"   /   "+(DisplayMode=="Custom"?"Custom ":"")+(ms*.001).ToString("0.##",CultureInfo.InvariantCulture)+" s";
            W<Button>("Apply").IsEnabled=online;
            W<Button>("Save").IsEnabled=true;
            W<Button>("Undo").IsEnabled=index>0;W<Button>("Redo").IsEnabled=index+1<snapshots.Count;
            SetLibraryStatus();
        }catch(Exception ex){Warn(ex.Message);W<Button>("Apply").IsEnabled=false;W<Button>("Save").IsEnabled=false;}
        Outline();
    }
    void Show(int stage,double fraction){
        if(render==null)return;
        preview.Source=render.PreviewFrame(stage,fraction);
        if(W<Border>("Lightbox").IsVisible)W<Image>("Large").Source=preview.Source;
        if(shownStage!=stage){
            string label=stage==0?"Preparing":stage==29?"Starting Windows":(stage<=14?"Applying":"Verifying")+"   "+stage+" / 28";
            W<TextBlock>("StageText").Text=label;
        }
        shownStage=stage;shownFraction=fraction;
        ignore=true;
        try{seek.Value=stage==0?0:stage-1+fraction;}finally{ignore=false;}
    }
    void Pause(bool keep=false){
        if(keep){playBase+=playwatch.Elapsed.TotalMilliseconds;resume=true;}
        else{playBase=0;resume=false;}
        CompositionTarget.Rendering-=PaintFrame;
        lastPaint=TimeSpan.MinValue;
        playwatch.Reset();W<Button>("Play").Content=keep?"▶  Resume":"▶   Play";
    }
    void Play(){
        if(renderTimer.IsEnabled || render==null){renderTimer.Stop();RefreshPreview();}
        times=Package.Schedule(Theme,Package.Speed(speed));
        if(times.Sum()==0){
            Show(29,1); 
            Status("Instant display","No intentional delay. Use the timeline to inspect each stage.");
            return;
        }
        W<Button>("Play").Content="Ⅱ   Pause";
        W<Border>("Outline").Visibility=Visibility.Collapsed;
        if(!resume)Show(0,1);
        render.WarmEnding();
        resume=false;
        lastPaint=TimeSpan.MinValue;
        CompositionTarget.Rendering-=PaintFrame;
        playwatch.Restart();CompositionTarget.Rendering+=PaintFrame;
    }
    // Use the compositor's paint cadence. A delayed frame never blocks the
    // timeline or builds a queue of obsolete bitmap readbacks on the UI thread.
    void PaintFrame(object sender,EventArgs args){
        if(!playwatch.IsRunning)return;
        if(args is RenderingEventArgs tick){
            if(tick.RenderingTime==lastPaint)return;
            lastPaint=tick.RenderingTime;
        }
        try{
            double elapsed=playBase+playwatch.Elapsed.TotalMilliseconds;
            int k=0;
            while(k<30 && elapsed>=times[k]){elapsed-=times[k];k++;}
            if(k>=30){Pause();if(shownStage!=29||shownFraction<1)Show(29,1);Outline();return;}
            if(k==0)return;
            double f=1;
            if(k==29){
                int span=Package.FinishSpan(Theme,times[29]);
                if(span>0)f=Math.Clamp(elapsed/span,.000001,1);
            }else if(Theme.Motion!="Steps")f=Math.Clamp(elapsed/Math.Max(1,times[k]),.000001,1);
            if(k!=shownStage || f!=shownFraction)Show(k,f);
        }catch(Exception e){Pause();Warn(e.Message);}
    }
    void OpenLarge(){W<Image>("Large").Source=preview.Source;W<Border>("Lightbox").Visibility=Visibility.Visible;}
    void CloseLarge(){W<Border>("Lightbox").Visibility=Visibility.Collapsed;W<Image>("Large").Source=null;}
    public static Task<byte[]> CompileAsync(Design t,int[] data,string speed,Action<int> callback){
        var done=new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread=new System.Threading.Thread(()=>{
            try{done.SetResult(Package.Create(t,data,speed,callback));}
            catch(Exception e){done.SetException(e);}
        }){IsBackground=true};
        thread.SetApartmentState(System.Threading.ApartmentState.STA);thread.Start();return done.Task;
    }
    async void BeginCommit(){
        if(busy||!online)return;
        renderTimer.Stop();Pause();
        try{
            Theme.Validate();
            busy=true;
            W<Border>("Working").Visibility=Visibility.Visible;
            W<Border>("Paint").Width=0;
            W<TextBlock>("WorkingNote").Text="Rendering your design locally…";
            var copy=Design.FromJson(Theme.Json());
            var dispatcher=Window.Dispatcher;
            var data=await CompileAsync(copy,offsets,speed,n=>{
                dispatcher.BeginInvoke(new Action(()=>{
                    W<Border>("Paint").Width=360.0*n/29;
                    W<TextBlock>("WorkingNote").Text=n==29?"Verifying the image package…":"Preparing stage "+n+" of 29";
                }));
            }).ConfigureAwait(false);
            dispatcher.BeginInvoke(new Action(()=>{Built=data;busy=false;Outcome="Apply";Window.Close();}));
        }catch(Exception ex){
            Window.Dispatcher.BeginInvoke(new Action(()=>{W<Border>("Working").Visibility=Visibility.Collapsed;busy=false;Warn(ex.Message);}));
        }
    }
    public void CloseForTest(){forceExit=true;Window.Close();}

    void BuildPalettes(){
        var items=W<System.Windows.Controls.Primitives.UniformGrid>("Palettes");
        items.Children.Clear();
        foreach(var key in Design.Styles){
            var d=Design.Preset(key);
            var panel=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            foreach(var n in new[]{"ProgressA","ProgressB","Accent"}){
                panel.Children.Add(new Ellipse{Width=14,Height=14,Fill=Paint(d.Colors[n]),Stroke=Paint("#0D1522"),StrokeThickness=1,Margin=new Thickness(n=="ProgressA"?0:-5,0,0,0)});
            }
            panel.Children.Add(Note("  "+key,12,plain,true));
            var b=Bttn("",()=>{
                if(W<CheckBox>("ColorsOnly").IsChecked==true){
                    Theme.Colors=new Dictionary<string,string>(d.Colors);Theme.Name=key;Theme.MixStops=null;
                }
                else{UseLook(Design.Preset(key));pendingName="";}
                Remember("Preset",true);Rebuild();
            });
            b.ToolTip=key+"   /   "+d.Meter+" dial. Undo restores your previous design.";
            b.Content=panel;b.Padding=new Thickness(2,0,2,0);
            b.BorderBrush=Paint(Theme.Name==key?"#65F8E4":"#2D3C51");
            b.Background=Paint(Theme.Name==key?"#183840":"#121C2B");
            items.Children.Add(b);
        }
    }
    public void Switch(string tab){
        if(!tabs.ContainsKey(tab))return;
        Tab=tab;
        foreach(var pair in tabs){
            bool sel=pair.Key==tab;
            pair.Value.Background=Paint(sel?"#183A42":"#101A28");
            pair.Value.Foreground=Paint(sel?blue:"#ABBED1");
            pair.Value.BorderBrush=Paint(sel?"#285661":"#101A28");
        }
        ignore=true;
        try{
            body.Children.Clear();W<ScrollViewer>("Scroll").ScrollToTop();
            W<Grid>("Canvas").Cursor=tab=="Layout"?Cursors.SizeAll:Cursors.Arrow;
            switch(tab){
                case "Mix":MixPanel();break;
                case "Colors":ColorsPanel();break;
                case "Layout":LayoutPanel();break;
                case "Type":TypePanel();break;
                case "Motion":MotionPanel();break;
                case "Art":ArtPanel();break;
            }
            Outline();
        }finally{ignore=false;}
    }
    static void SelectText(TextBox box){
        box.GotKeyboardFocus+=(s,e)=>box.SelectAll();
        box.PreviewMouseLeftButtonDown+=(s,e)=>{if(!box.IsKeyboardFocusWithin){e.Handled=true;box.Focus();box.SelectAll();}};
    }
    static void Hsv(Color c,out double h,out double s,out double v){
        double r=c.R/255d,g=c.G/255d,b=c.B/255d;v=Math.Max(r,Math.Max(g,b));
        double d=v-Math.Min(r,Math.Min(g,b));
        s=v==0?0:d/v;
        h=d==0?0:v==r?(g-b)/d:v==g?2+(b-r)/d:4+(r-g)/d;
        h=(h*60+360)%360;
    }
    static Color Rgb(double h,double s,double v){
        double c=v*s, x=c*(1-Math.Abs((h/60)%2-1)), k=v-c;
        (double r,double g,double b)=h<60?(c,x,0d):h<120?(x,c,0d):h<180?(0d,c,x):h<240?(0d,x,c):h<300?(x,0d,c):(c,0d,x);
        byte Unit(double n)=>(byte)Math.Clamp((int)Math.Round((n+k)*255),0,255);
        return Color.FromRgb(Unit(r),Unit(g),Unit(b));
    }
    static BitmapSource Wheel(){
        const int n=312;
        int[] bits=new int[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            double dx=(x+.5-n/2)/(n/2),dy=(y+.5-n/2)/(n/2),dist=Math.Sqrt(dx*dx+dy*dy);
            if(dist>1)continue;
            var c=Rgb((Math.Atan2(dy,dx)*180/Math.PI+360)%360,dist,1);
            bits[y*n+x]=(int)0x00ffffff&(c.R<<16|c.G<<8|c.B)|unchecked((int)0xff000000);
        }
        var img=BitmapSource.Create(n,n,96,96,PixelFormats.Bgra32,null,bits,n*4);
        img.Freeze();return img;
    }
    static readonly Dictionary<string,string> colorNames=new Dictionary<string,string>{
        {"Night","Base"},{"Deep","Depth"},{"Aurora","Light traces"},{"Iris","Secondary light"},{"Horizon","Horizon"},{"Surface","Panel fill"},{"Rim","Panel edge"},{"Rule","Dividers"},
        {"Ink","Main text"},{"Muted","Secondary text"},{"Brand","Brand text"},{"LogoA","Logo start"},{"LogoB","Logo end"},
        {"P","P-cores"},{"E","E-clusters"},{"Cache","Caches"},{"Request","Requests"},{"Readback","CPU values"},
        {"Waiting","Waiting"},{"Accepted","Accepted"},{"Passed","Verified"},{"Focus","Row focus"},
        {"ProgressA","Dial start"},{"ProgressB","Dial end"},{"Track","Dial track"},{"Number","Percentage"},{"OuterGlow","Dial glow"},
        {"BarA","Bar start"},{"BarB","Bar end"},{"Footer","Activity feed"},{"Accent","Handoff"}};
    static readonly string[][] sections={
        new[]{"Progress","ProgressA","ProgressB","Track","Number","OuterGlow","BarA","BarB","Accent"},
        new[]{"Backdrop & panels","Night","Deep","Aurora","Iris","Horizon","Surface","Rim","Rule"},
        new[]{"Voltage table","P","E","Cache","Request","Readback","Waiting","Accepted","Passed","Focus"},
        new[]{"Text & logo","Ink","Muted","Brand","LogoA","LogoB","Footer"}};
    bool filling;
    double hue,sat;
    TextBlock partTitle,lightText;
    TextBox hexbox; Slider light; Border colorSample; Ellipse cursor;
    public void SetColor(string k,string value,bool fromHsv=false){
        if(!colorNames.ContainsKey(k))throw new ArgumentException("Unknown channel");
        string normalized=Hex(Artist.Parse(value));Theme.Colors[k]=normalized;Theme.MixStops=null;
        if(Theme.Name!="Custom"){Theme.Name="Custom";BuildPalettes();}
        if(Tab=="Colors"){
            chips[k].Background=Paint(normalized);paints[k].ToolTip=normalized;
            if(SelectedColor==k)ReadColor(!fromHsv);
        }
        Remember(k);
    }
    void SelectColor(string k){
        SelectedColor=k;
        foreach(var entry in paints)entry.Value.BorderBrush=Paint(entry.Key==k?blue:"#26374B");
        ReadColor(true);
        W<ScrollViewer>("Scroll").ScrollToTop();
    }
    void ReadColor(bool reset){
        filling=true;
        try{
            string code=Tab=="Mix"?mixColors[mixIndex]:Theme.Colors[SelectedColor];
            Color color=Artist.Parse(code);
            partTitle.Text=Tab=="Mix"?mixNames[mixIndex]:colorNames[SelectedColor];
            if(reset){Hsv(color,out hue,out sat,out double v);light.Value=v*100;}
            lightText.Text=Math.Round(light.Value)+"%";
            light.Foreground=new SolidColorBrush(Rgb(hue,sat,1));
            colorSample.Background=Paint(code);
            if(!hexbox.IsKeyboardFocusWithin || hexbox.Text.ToUpperInvariant()!=code)hexbox.Text=code;
            hexbox.BorderBrush=Paint("#384D65");
            Canvas.SetLeft(cursor,78+75*sat*Math.Cos(hue*Math.PI/180)-7);
            Canvas.SetTop(cursor,78+75*sat*Math.Sin(hue*Math.PI/180)-7);
        }finally{filling=false;}
    }
    void ColorPicker(bool mixing){
        void Change(string value,bool drag=false){
            if(mixing)ChangeMixColor(value,drag);else SetColor(SelectedColor,value,drag);
        }
        var pick=new Grid{Height=162,Margin=new Thickness(0,1,0,4)};
        pick.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(163)});
        pick.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        var circle=new Canvas{Width=156,Height=156,Background=Brushes.Transparent,Cursor=Cursors.Cross};
        var img=new Image{Source=Wheel(),Width=156,Height=156,Stretch=Stretch.Fill};
        circle.Children.Add(img);
        cursor=new Ellipse{Width=14,Height=14,Stroke=Brushes.White,StrokeThickness=2.5,Fill=Paint("#142238"),IsHitTestVisible=false};
        circle.Children.Add(cursor);
        void Pick(Point pt){
            double dx=pt.X-78,dy=pt.Y-78;
            hue=(Math.Atan2(dy,dx)*180/Math.PI+360)%360;
            sat=Math.Min(1,Math.Sqrt(dx*dx+dy*dy)/77);
            if(light.Value<=.01){filling=true;light.Value=100;filling=false;}
            Change(Hex(Rgb(hue,sat,light.Value/100)),true);
        }
        circle.MouseLeftButtonDown+=(s,e)=>{circle.CaptureMouse();Pick(e.GetPosition(circle));};
        circle.MouseMove+=(s,e)=>{if(circle.IsMouseCaptured && e.LeftButton==MouseButtonState.Pressed)Pick(e.GetPosition(circle));};
        circle.MouseLeftButtonUp+=(s,e)=>circle.ReleaseMouseCapture();
        pick.Children.Add(circle);
        var right=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(15,0,0,0)};
        Grid.SetColumn(right,1);pick.Children.Add(right);
        partTitle=Note("",16,plain,true);right.Children.Add(partTitle);
        var entry=new DockPanel{Margin=new Thickness(0,10,0,13)};
        colorSample=Block(null,"#080E17",6,0);colorSample.Width=34;colorSample.Margin=new Thickness(0,0,7,0);
        colorSample.BorderThickness=new Thickness(1);colorSample.BorderBrush=Paint("#576C83");
        entry.Children.Add(colorSample);
        hexbox=new TextBox{FontFamily=new FontFamily("Consolas"),FontSize=15,MaxLength=7,ToolTip="Six hex digits, e.g. #3BE6DB"};
        SelectText(hexbox);
        hexbox.TextChanged+=(s,e)=>{
            if(filling || ignore)return;
            string code=hexbox.Text.Trim().TrimStart('#');
            if(code.Length==6 && code.All(Uri.IsHexDigit))Change("#"+code);
            else hexbox.BorderBrush=Paint("#F89278");
        };
        hexbox.LostKeyboardFocus+=(s,e)=>ReadColor(true);
        entry.Children.Add(hexbox);right.Children.Add(entry);
        var hs=new DockPanel();
        lightText=Note("",12,dim);DockPanel.SetDock(lightText,Dock.Right);
        hs.Children.Add(lightText);hs.Children.Add(Note("Brightness",12,dim));right.Children.Add(hs);
        light=new Slider{Minimum=0,Maximum=100,Value=100};
        light.ValueChanged+=(s,e)=>{if(!filling&&!ignore)Change(Hex(Rgb(hue,sat,light.Value/100)),true);};
        right.Children.Add(light);
        var reset=Bttn("Reset this color",()=>Change(mixing?mixOriginal[mixIndex]:new Design().Colors[SelectedColor]));
        reset.Padding=new Thickness(4,1,4,1);reset.Margin=new Thickness(0,1,0,0);reset.MinHeight=25;reset.FontSize=11.5;right.Children.Add(reset);
        body.Children.Add(Block(pick,"#0B1421",12,9));
    }
    void ColorsPanel(){
        paints.Clear();chips.Clear();
        ColorPicker(false);
        var quick=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=11,Height=32,Margin=new Thickness(0,9,0,0)};
        foreach(var c in new[]{"#FFFFFF","#B7C5D7","#171E30","#030510","#27D2FC","#68FFD4","#BAA1FF","#FB69DF","#FF506D","#FF9F51","#FFE55B"}){
            var btn=Bttn("",()=>SetColor(SelectedColor,c));
            btn.ToolTip=c;btn.MinHeight=0;btn.Width=22;btn.Height=22;btn.Padding=new Thickness(0);btn.Background=Paint(c);
            quick.Children.Add(btn);
        }
        body.Children.Add(quick);
        foreach(var block in sections){
            Title(block[0]);
            var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
            foreach(string k in block.Skip(1)){
                var chip=Bttn("",()=>SelectColor(k));
                var stack=new DockPanel{Width=140};
                var color=Block(null,Theme.Colors[k],5,0);
                color.Margin=new Thickness(0,0,9,0);color.Width=23;color.Height=21;
                color.BorderThickness=new Thickness(.6);color.BorderBrush=Paint("#59667C");
                stack.Children.Add(color);stack.Children.Add(Note(colorNames[k],12.3,plain,false));
                chip.Content=stack;chip.ToolTip=Theme.Colors[k];chip.Height=36;chip.Padding=new Thickness(3,0,3,0);
                chip.Margin=new Thickness(0,2,6,3);
                chip.Background=Paint("#131F30");
                grid.Children.Add(chip);paints[k]=chip;chips[k]=color;
            }
            body.Children.Add(grid);
        }
        SelectColor(SelectedColor);
    }

    void Combo(string label,string[] options,string value,Action<string> setter){
        var grid=new Grid{Margin=new Thickness(0,4,0,5)};
        grid.Children.Add(Note(label,13));
        var c=new ComboBox{Width=190,HorizontalAlignment=HorizontalAlignment.Right,ItemsSource=options,SelectedItem=value};
        c.SelectionChanged+=(s,e)=>{if(!ignore && c.SelectedItem!=null)Guard(()=>setter(c.SelectedItem.ToString()));};
        grid.Children.Add(c);body.Children.Add(grid);
    }
    void Option(string key,string label){
        var prop=typeof(Design).GetProperty(key);
        Combo(label,Design.Choices[key],(string)prop.GetValue(Theme),v=>{
            if(key=="Backdrop" && v=="Image" && String.IsNullOrEmpty(Theme.Wallpaper)){SelectImage(false);Switch("Art");return;}
            if(key=="WordmarkStyle" && v=="Image" && String.IsNullOrEmpty(Theme.LogoPng)){SelectImage(true);Switch("Art");return;}
            prop.SetValue(Theme,v);Remember(key,true);
        });
    }
    readonly Dictionary<string,Action<int,int>> positionFields=new Dictionary<string,Action<int,int>>();
    void Range(string label,int v,int min,int max,string unit,Action<int> changed,int step=1){
        var panel=new Grid{Height=35,Margin=new Thickness(0,2,0,1)};
        panel.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(127)});
        panel.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        panel.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(69)});
        panel.Children.Add(Note(label));
        var box=new TextBox{MaxLength=6,Text=v.ToString(CultureInfo.InvariantCulture),MinHeight=27,Height=28,Padding=new Thickness(4,1,4,1),
            FontFamily=new FontFamily("Consolas"),FontSize=13,TextAlignment=TextAlignment.Center,ToolTip=min+" to "+max+" "+unit};
        SelectText(box);
        var sld=new Slider{Minimum=min,Maximum=max,SmallChange=step,LargeChange=Math.Max(step,(max-min)/10),Value=v,TickFrequency=step,IsSnapToTickEnabled=true,
            VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,10,0)};
        var pair=new DockPanel();
        var suffix=Note(unit,11,dim);suffix.Margin=new Thickness(4,0,0,0);DockPanel.SetDock(suffix,Dock.Right);
        pair.Children.Add(suffix);pair.Children.Add(box);
        bool hold=false;
        if(label=="Horizontal" || label=="Vertical"){
            positionFields[label]=(limit,value)=>{
                hold=true;sld.Maximum=Math.Max(limit,1);sld.Value=value;
                box.Text=value.ToString(CultureInfo.InvariantCulture);box.ToolTip="0 to "+limit+" px";
                sld.IsEnabled=box.IsEnabled=limit>0;
                hold=false;
            };
        }
        sld.ValueChanged+=(s,e)=>{
            if(ignore || hold)return;
            int next=(int)Math.Round(e.NewValue);
            box.Text=next.ToString(CultureInfo.InvariantCulture);changed(next);
        };
        void CommitNumber(){
            if(ignore||hold)return;
            if(int.TryParse(box.Text,out int n)){
                n=Math.Clamp(n,min,(int)sld.Maximum);
                if((int)sld.Value!=n){hold=true;sld.Value=n;hold=false;changed(n);}
            }
            box.Text=((int)sld.Value).ToString(CultureInfo.InvariantCulture);
        }
        box.LostKeyboardFocus+=(s,e)=>CommitNumber();
        box.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){CommitNumber();e.Handled=true;}};
        Grid.SetColumn(sld,1);Grid.SetColumn(pair,2);
        panel.Children.Add(sld);panel.Children.Add(pair);body.Children.Add(panel);
    }
    void Scale(string key,string label,string unit="%",int step=1){
        var p=typeof(Design).GetProperty(key);var range=Design.Ranges[key];
        Range(label,(int)p.GetValue(Theme),range[0],range[1],unit,x=>{p.SetValue(Theme,x);Remember(key);},step);
    }
    void Toggle(string label,bool value,Action<bool> changed){
        var sw=new CheckBox{Content=label,FontSize=13,IsChecked=value,Margin=new Thickness(0,7,0,6)};
        sw.Click+=(s,e)=>{if(!ignore)changed(sw.IsChecked==true);};
        body.Children.Add(sw);
    }
    void Flag(string key,string label){
        var p=typeof(Design).GetProperty(key);
        Toggle(label,(bool)p.GetValue(Theme),v=>{p.SetValue(Theme,v);Remember(key,true);});
    }
    void Outline(){
        var line=W<Border>("Outline");
        var p=Theme.Parts[SelectedLayer];var b=Design.Bounds[SelectedLayer];
        line.Visibility=(Tab=="Layout" && p.Visible && !playwatch.IsRunning)?Visibility.Visible:Visibility.Collapsed;
        Canvas.SetLeft(line,p.X);Canvas.SetTop(line,p.Y);
        line.Width=b.Width*p.Size*.01;line.Height=Math.Max(12,b.Height*p.Size*.01);
    }
    void Bound(string k){
        var p=Theme.Parts[k];var b=Design.Bounds[k];
        p.Size=Math.Max(30,Math.Min(p.Size,Math.Min(180,(int)Math.Floor(Math.Min(128000/b.Width,80000/b.Height)))));
        p.X=Math.Clamp(Math.Round(p.X),0,Math.Floor(1280-b.Width*p.Size*.01));
        p.Y=Math.Clamp(Math.Round(p.Y),0,Math.Floor(800-b.Height*p.Size*.01));
    }
    void StartDrag(object sender,MouseButtonEventArgs evt){
        if(Tab!="Layout"||busy)return;
        var canvas=(Grid)sender;
        var pt=evt.GetPosition(canvas);
        string picked=null;
        foreach(string key in Design.Bounds.Keys.Reverse()){
            var p=Theme.Parts[key];var b=Design.Bounds[key];
            if(!p.Visible || !new Rect(p.X,p.Y,b.Width*p.Size*.01,Math.Max(14,b.Height*p.Size*.01)).Contains(pt))continue;
            picked=key;break;
        }
        if(picked==null)return;
        SelectedLayer=picked;
        Pause();dragging=true;anchor=pt;
        origX=Theme.Parts[picked].X;origY=Theme.Parts[picked].Y;
        canvas.CaptureMouse();evt.Handled=true;Outline();
    }
    void MoveLayer(object sender,MouseEventArgs evt){
        if(!dragging)return;
        if(evt.LeftButton!=MouseButtonState.Pressed){FinishDrag();return;}
        var pt=evt.GetPosition((Grid)sender);
        var p=Theme.Parts[SelectedLayer];
        p.X=origX+pt.X-anchor.X;p.Y=origY+pt.Y-anchor.Y;
        Bound(SelectedLayer);Outline();QueueRefresh();
    }
    void FinishDrag(){
        if(!dragging)return;
        dragging=false;W<Grid>("Canvas").ReleaseMouseCapture();
        Remember("drag",true);Switch("Layout");Outline();
    }
    void LayoutPanel(){
        positionFields.Clear();
        Title("Composition",false);
        Explain("Drag a layer in the preview, or select it below to position it precisely.");
        var layout=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        foreach(var preset in Design.Layouts){
            var button=Bttn(preset,()=>{Theme.Arrange(preset);SelectedLayer=preset=="Focus"?"Gauge":"Table";Remember("Arrange",true);Switch("Layout");});
            layout.Children.Add(button);
        }
        body.Children.Add(layout);
        Title("Layer");
        Combo("Selected",Design.Bounds.Keys.ToArray(),SelectedLayer,v=>{SelectedLayer=v;Switch("Layout");});
        string k=SelectedLayer;
        var p=Theme.Parts[k];var b=Design.Bounds[k];
        Toggle("Show layer",p.Visible,v=>{p.Visible=v;Remember(k,true);Outline();});
        int maxSize=Math.Min(180,(int)Math.Floor(Math.Min(128000/b.Width,80000/b.Height)));
        void UpdateLimits(){
            positionFields["Horizontal"]((int)Math.Floor(1280-b.Width*p.Size*.01),(int)p.X);
            positionFields["Vertical"]((int)Math.Floor(800-b.Height*p.Size*.01),(int)p.Y);
        }
        Range("Scale",p.Size,30,maxSize,"%",v=>{p.Size=v;Bound(k);UpdateLimits();Remember("size"+k);Outline();});
        Range("Opacity",p.Opacity,0,100,"%",v=>{p.Opacity=v;Remember("opacity"+k);});
        Range("Horizontal",(int)p.X,0,1279,"px",v=>{p.X=v;Bound(k);Remember("left"+k);Outline();});
        Range("Vertical",(int)p.Y,0,799,"px",v=>{p.Y=v;Bound(k);Remember("top"+k);Outline();});
        UpdateLimits();
        var actions=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,6,0,0)};
        actions.Children.Add(Bttn("Center layer",()=>{
            p.X=(1280-b.Width*p.Size*.01)/2;p.Y=(800-b.Height*p.Size*.01)/2;Bound(k);Remember("Center",true);Switch("Layout");
        }));
        actions.Children.Add(Bttn("Reset layer",()=>{Theme.Parts[k]=Design.DefaultParts()[k];Remember("resetlayer",true);Switch("Layout");}));
        body.Children.Add(actions);
        Hair();Title("Table & counters");
        Option("Rows","Rows");Option("Marker","Core markers");
        Scale("RowSpacing","Row spacing");
        Flag("ColumnLabels","Column headings");Flag("Icons","Status symbols");
        Flag("GuideLines","Dividers");Flag("Metrics","Result counters");
        Flag("Percent","Percentage");Flag("Indicator","Dial and footer indicators");
    }
    static readonly string[][] texts={
        new[]{"Header","Brand","Tagline","Device","Hardware","Sign"},
        new[]{"Table headings","Heading","Unit","Target","Wanted","Read","State"},
        new[]{"Stages","Prepare","Apply","Verify","Ready","IdleNote","ApplyNote","VerifyNote","Complete"},
        new[]{"Status labels","Waiting","Accepted","Passed","CountA","CountB","CountC"},
        new[]{"Bottom line","Standby","Success","Loading","Launch"},
        new[]{"Target names","P0","P1","P2","P3","P4","P5","P6","P7","E0","E1","E2","E3","PCACHE","ECACHE"}
    };
    static readonly Dictionary<string,string> captionMap=new Dictionary<string,string>{
        {"Sign","Signature"},{"Wanted","Request"},{"Read","Reply"},{"IdleNote","Preparing"},{"ApplyNote","Applying"},{"VerifyNote","Verifying"},
        {"Ready","Final phase"},{"CountA","Matches"},{"CountB","Verified"},{"CountC","Thread count"},{"Passed","Verified"},{"Standby","At start"},
        {"Loading","During boot"},{"Launch","Handoff"},{"Complete","Final caption"}
    };
    void Caption(string key){
        var grid=new Grid{Margin=new Thickness(0,3,0,4)};
        grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(103)});
        grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        var cap=Note(captionMap.TryGetValue(key,out var label)?label:key,12.5);
        var box=new TextBox{Text=Theme.Copy[key],MaxLength=86,MinHeight=31,ToolTip=key};
        SelectText(box);
        box.TextChanged+=(s,e)=>{if(!ignore){Theme.Copy[key]=box.Text;Remember(key);}};
        Grid.SetColumn(box,1);grid.Children.Add(cap);grid.Children.Add(box);body.Children.Add(grid);
    }
    static readonly string[] fontNames=Fonts.SystemFontFamilies.Select(x=>x.Source).Where(x=>x.IndexOfAny(new[]{'/',':','\\','#','@',',','%'})<0).Distinct().OrderBy(x=>x).ToArray();
    void TypePanel(){
        Title("Typography",false);
        Explain("Pick fonts installed on this PC. Lettering is rendered into your theme before it reaches the boot screen.");
        Combo("Headings",fontNames,Theme.HeadingFont,v=>{Theme.HeadingFont=v;Remember("HeadingFont",true);});
        Combo("Body",fontNames,Theme.TextFont,v=>{Theme.TextFont=v;Remember("TextFont",true);});
        Combo("Numbers",fontNames,Theme.NumericFont,v=>{Theme.NumericFont=v;Remember("NumericFont",true);});
        Scale("ScaleTitle","Heading size");Scale("ScaleText","Body size");Scale("ScaleDigits","Voltage size");Scale("ScaleFigure","Percent size");
        Scale("Precision","Decimal places","");
        Hair();
        foreach(var block in texts){Title(block[0]);foreach(var key in block.Skip(1))Caption(key);}
    }
    void MotionPanel(){
        Title("Animation",false);
        Explain("The preview plays sample results. At startup each step waits for the processor to report back.");
        Option("Motion","Transition");Option("FocusStyle","Active row");Option("Strip","Progress bar");Option("Meter","Gauge");
        Title("Circular loader");
        Explain("The ring runs clockwise from 12 o’clock back to 12. Adjust the start angle or direction below to customize it.");
        if(Theme.Meter=="Eclipse")Explain("The crescent closes as replies arrive. Expand to black turns the last verified phase into a full-screen eclipse.");
        Option("Tip","Leading edge");
        string[] beamKeys=Design.Choices["BeamColor"];
        string[] beamLabels=beamKeys.Select(x=>colorNames[x]).ToArray();
        Combo("Trail color",beamLabels,colorNames[Theme.BeamColor],v=>{
            Theme.BeamColor=beamKeys[Array.IndexOf(beamLabels,v)];Remember("BeamColor",true);
        });
        Scale("Trail","Trail length","°");Scale("TipLight","Tip intensity");Scale("StartAngle","Start angle","°");
        Flag("Reverse","Counterclockwise");Flag("Echo",Theme.Meter=="Eclipse"?"Illuminate the corona":"Inner sweep");Flag("FinishPulse",Theme.Meter=="Eclipse"?"Expand to black":"Animate completion");
        body.Children.Add(Bttn("Reset to 12 o’clock  ·  Clockwise",()=>{
            Theme.StartAngle=0;Theme.Reverse=false;Remember("Ring orientation",true);Switch("Motion");
        }));
        Scale("Thickness","Ring width","px");Scale("SmallTicks","Dial ticks","");Scale("ProgressHeight","Bar height","px");
        Flag("Ticks","Gauge tick marks");Flag("Glow","Light trails");Scale("Light","Glow intensity");
        Hair();Title("Playback");
        Scale("Detail","Motion detail","/12");
        Explain("Up to 12 distinct positions per CPU step. The exporter reduces detail only when the artwork needs more space than the boot renderer allows.");
        Combo("Timing",Design.Choices["ProfileTime"],Theme.ProfileTime,v=>{
            Theme.ProfileTime=v;
            if(v=="Custom" && speed=="Instant")speed="Standard";
            Remember("Timing",true);Switch("Motion");RefreshTimingModes();
        });
        if(Theme.ProfileTime=="Custom")Scale("WaitMs","Total delay","ms",50);
        Scale("Intro","Opening pause");Scale("ActiveShare","Active motion");
        Explain("Instant skips the wait. Normal runs for 1.65 seconds, Extended for 4, Extended+ for 6 and Extended++ for 8. Custom keeps your own duration.");
    }
    void SelectImage(bool icon){
        var dialog=new OpenFileDialog{Title=icon?"Select logo":"Select background",Filter="PNG or JPEG|*.png;*.jpg;*.jpeg"};
        if(dialog.ShowDialog(Window)!=true)return;
        string image=Artist.ImportImage(dialog.FileName,icon);
        if(icon){Theme.LogoPng=image;Theme.WordmarkStyle="Image";Theme.Parts["Logo"].Visible=true;}
        else {Theme.Wallpaper=image;Theme.Backdrop="Image";}
        Remember(icon?"Logo":"Image",true);
    }
    void ArtPanel(){
        Title("Complete designs",false);
        var looks=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        looks.Children.Add(Bttn("Circuit",()=>{pendingName="";UseLook(new Design());Remember("Circuit design",true);Rebuild();}));
        looks.Children.Add(Bttn("Aurora glass",()=>Guard(()=>{
            var path=Path.Combine(folder,"Themes","Presets","Aurora.g615theme");
            if(!File.Exists(path))throw new IOException("Aurora preset missing.");
            pendingName="";UseLook(Design.Read(path));Remember("Aurora design",true);Rebuild();
        })));
        looks.Children.Add(Bttn("Eclipse",()=>{pendingName="";UseLook(Design.Preset("Eclipse"));Remember("Eclipse design",true);Rebuild();}));
        looks.Children.Add(Bttn("Eclipse Classic",()=>Guard(()=>{
            var path=Path.Combine(folder,"Themes","Presets","Eclipse Classic.g615theme");
            if(!File.Exists(path))throw new IOException("Eclipse Classic preset missing.");
            pendingName="";UseLook(Design.Read(path));Remember("Eclipse Classic",true);Rebuild();
        })));
        body.Children.Add(looks);
        Explain("Loads a complete design. Use Undo to return to your edits.");
        Title("Background");
        Option("Backdrop","Style");Scale("Strength","Light intensity");Scale("Lines","Grid intensity");Flag("Stars","Fine stars");
        var b=Bttn("Choose background image…",()=>Guard(()=>{SelectImage(false);Switch("Art");}));body.Children.Add(b);
        if(Theme.Wallpaper.Length>0){
            Scale("Dim","Image shade");
            body.Children.Add(Bttn("Remove picture",()=>{Theme.Wallpaper="";Theme.Backdrop="Aurora";Remember("clearimage",true);Switch("Art");}));
        }
        Hair();Title("Panels & edges");
        Option("Cards","Panels");Scale("Tint","Panel opacity");Scale("Luster","Reflections");
        Scale("Bevel","Corner cut","px");Scale("Roundness","Glass radius","px");Scale("Channel","Edge lighting");
        Flag("Traces","Light strips");Flag("Etching","Instrument markings");
        Hair();Title("Logo");
        Option("WordmarkStyle","Mark");
        body.Children.Add(Bttn("Choose logo image…",()=>Guard(()=>{SelectImage(true);Switch("Art");})));
        if(Theme.LogoPng.Length>0)body.Children.Add(Bttn("Remove logo image",()=>{Theme.LogoPng="";Theme.WordmarkStyle="Prism";Remember("clearlogo",true);Switch("Art");}));
        Hair();Title("Display");
        Combo("Resolution",new[]{"1280 × 800","1920 × 1200","2560 × 1600"},Theme.Width+" × "+Theme.Width*5/8,v=>{Theme.Width=int.Parse(v.Split(' ')[0]);Remember("resolution",true);});
        Option("Alignment","Screen fit");
        Explain("Fit retains the 16:10 proportions. Stretch fills other aspect ratios. Smaller files load faster. The emergency status display stays built in.");
    }
 }
}
