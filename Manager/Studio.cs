// G615UV 5 / Windows-only theme authoring. Only bounded raster data reaches UEFI.
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Threading.Tasks;
namespace G615Studio {
 public sealed class Placement {
    public double X {get;set;}
    public double Y {get;set;}
    public int Size {get;set;}=100;
    public int Opacity {get;set;}=100;
    public bool Visible {get;set;}=true;
    public Placement() {}
    public Placement(double x,double y){X=x;Y=y;}
 }
 public sealed class Design {
    public int Version {get;set;}=1;
    public string Name {get;set;}="Circuit";
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string[] MixStops {get;set;}
    public Dictionary<string,string> Colors {get;set;}=new Dictionary<string,string>{
      {"Night","#02060B"},{"Deep","#061421"},{"Aurora","#00D7FF"},{"Iris","#056AFF"},{"Horizon","#008DDD"},
      {"Surface","#061221"},{"Rim","#64DBFC"},{"Rule","#4483AA"},{"Ink","#E3F7FF"},{"Muted","#86ACC4"},
      {"Brand","#EDF9FF"},{"LogoA","#64F6FF"},{"LogoB","#138FFF"},{"P","#2FEAFF"},{"E","#669FFF"},{"Cache","#FFA342"},
      {"Request","#B7D5E9"},{"Readback","#F0FBFF"},{"Waiting","#6F8CA3"},{"Accepted","#64AFFF"},{"Passed","#48F1E1"},
      {"Focus","#00C9FF"},{"ProgressA","#1062FF"},{"ProgressB","#29F8FF"},{"Track","#173850"},{"Number","#F4FBFF"},
      {"OuterGlow","#00BFFF"},{"BarA","#077DFF"},{"BarB","#36F3FF"},{"Footer","#BBDEEF"},{"Accent","#FFAB49"}};
    public Dictionary<string,string> Copy {get;set;}=new Dictionary<string,string>{
      {"Brand","G615UV"},{"Tagline","BOOT PROFILE  /  05"},{"Device","ROG STRIX  G615JPR"},{"Hardware","INTEL CORE i9-14900HX    /    BIOS 321"},
      {"Heading","VOLTAGE OFFSETS"},{"Unit","MILLIVOLTS"},{"Target","TARGET"},{"Wanted","REQUEST"},{"Read","CPU REPLY"},{"State","STATUS"},
      {"Prepare","Preparing"},{"Apply","Applying"},{"Verify","Verifying"},{"Ready","Ready"},{"Waiting","Waiting"},{"Accepted","Accepted"},{"Passed","Verified"},
      {"IdleNote","Inspecting processor"},{"ApplyNote","Reading CPU replies"},{"VerifyNote","Checking all threads"},{"Complete","Profile verified"},
      {"CountA","Matched"},{"CountB","Verified"},{"CountC","Threads"},{"Standby","Waiting for CPU readback"},
      {"Success","All offsets verified   /   Boot log saved"},{"Loading","WINDOWS LOADER READY"},{"Launch","STARTING WINDOWS"},{"Sign",""},
      {"P0","P-core 0"},{"P1","P-core 1"},{"P2","P-core 2"},{"P3","P-core 3"},{"P4","P-core 4"},{"P5","P-core 5"},{"P6","P-core 6"},{"P7","P-core 7"},
      {"E0","E-cluster 0"},{"E1","E-cluster 1"},{"E2","E-cluster 2"},{"E3","E-cluster 3"},{"PCACHE","P-cache"},{"ECACHE","E-cache"}};
    public Dictionary<string,Placement> Parts {get;set;}=DefaultParts();
    public static Dictionary<string,Placement> DefaultParts(){
        return new Dictionary<string,Placement>{
          {"Logo",new Placement(51,30)},{"Wordmark",new Placement(117,31)},{"Badge",new Placement(284,42)},
          {"Hardware",new Placement(805,28)},{"Table",new Placement(50,117)},{"Gauge",new Placement(797,117)},
          {"Rail",new Placement(54,705)},{"Activity",new Placement(54,726)},{"Handoff",new Placement(928,725)},{"Signature",new Placement(468,43)}};
    }
    public static readonly Dictionary<string,Size> Bounds=new Dictionary<string,Size>{
      {"Logo",new Size(54,53)},{"Wordmark",new Size(156,55)},{"Badge",new Size(179,31)},{"Hardware",new Size(421,62)},
      {"Table",new Size(722,559)},{"Gauge",new Size(433,559)},{"Rail",new Size(1172,9)},{"Activity",new Size(864,45)},
      {"Handoff",new Size(298,46)},{"Signature",new Size(332,36)}};
    public string HeadingFont {get;set;}="Bahnschrift";
    public string TextFont {get;set;}="Bahnschrift";
    public string NumericFont {get;set;}="Consolas";
    public string Wallpaper {get;set;}="";
    public string LogoPng {get;set;}="";
    public string Backdrop {get;set;}="Grid";
    public string WordmarkStyle {get;set;}="Vector";
    public string Meter {get;set;}="Flux";
    public string Strip {get;set;}="Lightline";
    public string Motion {get;set;}="Linear";
    public string FocusStyle {get;set;}="Trace";
    public string Alignment {get;set;}="Fit";
    public string Rows {get;set;}="Grouped";
    public string Cards {get;set;}="Circuit";
    public string Marker {get;set;}="Slant";
    public string ProfileTime {get;set;}="Follow manager";
    public int WaitMs {get;set;}=4000;
    public int ActiveShare {get;set;}=70;
    public int Intro {get;set;}=3;
    public int Roundness {get;set;}=3;
    public int ScaleText {get;set;}=100;
    public int ScaleDigits {get;set;}=100;
    public int ScaleTitle {get;set;}=100;
    public int ScaleFigure {get;set;}=100;
    public int Tint {get;set;}=91;
    public int Luster {get;set;}=85;
    public int Light {get;set;}=100;
    public int Strength {get;set;}=83;
    public int Dim {get;set;}=36;
    public int SmallTicks {get;set;}=88;
    public int Thickness {get;set;}=7;
    public int ProgressHeight {get;set;}=8;
    public int Precision {get;set;}=3;
    public int RowSpacing {get;set;}=100;
    public int Width {get;set;}=2560;
    public bool Icons {get;set;}=true;
    public bool GuideLines {get;set;}=true;
    public bool Ticks {get;set;}=true;
    public bool Stars {get;set;}=false;
    public bool Traces {get;set;}=true;
    public bool Etching {get;set;}=true;
    public int Bevel {get;set;}=21;
    public int Lines {get;set;}=47;
    public int Channel {get;set;}=88;
    public int Trail {get;set;}=42;
    public int TipLight {get;set;}=98;
    public int StartAngle {get;set;}=0;
    public int Detail {get;set;}=12;
    public bool Reverse {get;set;}=false;
    public bool Echo {get;set;}=true;
    public bool FinishPulse {get;set;}=true;
    public string BeamColor {get;set;}="ProgressB";
    public string Tip {get;set;}="Spark";
    public bool Percent {get;set;}=true;
    public bool Metrics {get;set;}=true;
    public bool ColumnLabels {get;set;}=true;
    public bool Glow {get;set;}=true;
    public bool Indicator {get;set;}=true;
    public static readonly string[] Keys={"P0","P1","P2","P3","P4","P5","P6","P7","E0","E1","E2","E3","PCACHE","ECACHE"};
    public static readonly string[] Styles={"Circuit","Lagoon","Ember","Ultraviolet","Monochrome","Daybreak","Ion","Velocity","Solstice","Synthwave","Polar","Parallax","Tangerine","Afterburn","Copper","Sundown","Citrus","Eclipse"};
    public static readonly string[] Layouts={"Dashboard","Mirrored","Focus","Compact"};
    public static Design Preset(string id){
        var v=new Design();
        v.Palette(id);
        switch(id){
         case "Lagoon":
            v.Meter="Twin";v.Strip="Line";v.WordmarkStyle="Pulse";
            v.Trail=48;v.SmallTicks=72;v.Thickness=5;v.Tip="Diamond";
            v.Lines=27;v.Bevel=14;v.Marker="Line";v.Tint=95;v.Cards="Circuit";
            v.Colors["Accent"]="#AEFF77";v.Colors["OuterGlow"]="#28EAC3";
            break;
         case "Ember":
            v.Meter="Reactor";v.WordmarkStyle="Bolt";v.Strip="Lightline";v.SmallTicks=96;
            v.Thickness=13;v.Bevel=31;v.Trail=36;v.Lines=37;v.Tip="Blade";
            v.Colors["Accent"]="#FFCE61";v.Colors["P"]="#FF9A45";v.Colors["ProgressB"]="#FFE589";
            v.Tint=94;v.Luster=65;v.ProgressHeight=10;v.Backdrop="Grid";
            break;
         case "Ultraviolet":
            v.Meter="Halo";v.WordmarkStyle="Vector";v.SmallTicks=70;
            v.Trail=62;v.Thickness=6;v.Marker="Slant";v.Tip="Diamond";v.Light=97;
            v.Tint=85;v.Bevel=27;v.Colors["Accent"]="#FFA1D8";v.Lines=62;
            break;
         case "Monochrome":
            v.Meter="Reactor";v.WordmarkStyle="Prism";v.SmallTicks=56;
            v.Trail=24;v.Strip="Steps";v.Light=60;v.Bevel=9;v.Lines=20;v.Thickness=8;
            v.Marker="Square";v.FocusStyle="Line";v.Tip="Blade";v.Echo=false;
            v.Colors["Accent"]="#FF7846";v.Colors["Passed"]="#E6FFF5";v.ProgressHeight=4;
            break;
         case "Daybreak":
            v.Meter="Twin";v.Backdrop="Gradient";v.Ticks=true;v.Thickness=5;v.SmallTicks=72;
            v.Light=39;v.Marker="Line";v.Bevel=14;v.Traces=true;v.Luster=88;
            v.FocusStyle="Trace";v.Colors["Rim"]="#23738F";v.Colors["Rule"]="#436689";
            v.Tip="Spark";v.Colors["Accent"]="#005A76";v.Tint=74;v.Strip="Line";
            break;
         case "Ion":
            v.Meter="Vector";v.Tip="Blade";v.WordmarkStyle="Bolt";v.SmallTicks=96;
            v.Thickness=9;v.Marker="Slant";v.Trail=35;v.Bevel=26;v.Lines=31;v.Strip="Lightline";
            v.FocusStyle="Line";v.BeamColor="ProgressB";v.Tint=96;v.ProgressHeight=5;
            break;
         case "Velocity":
            v.Meter="Halo";v.Tip="Blade";v.WordmarkStyle="Vector";v.SmallTicks=80;
            v.Thickness=8;v.Marker="Line";v.Trail=46;v.Bevel=32;v.Lines=53;v.Strip="Fluid";
            v.Rows="Alternating";v.BeamColor="ProgressB";v.ProgressHeight=5;
            break;
         case "Solstice":
            v.Meter="Reactor";v.Tip="Diamond";v.WordmarkStyle="Prism";v.SmallTicks=56;
            v.Thickness=9;v.Marker="Square";v.Trail=31;v.Bevel=12;v.Lines=14;v.Strip="Steps";
            v.Backdrop="Halo";v.Tint=95;v.Light=90;v.ProgressHeight=6;v.Echo=false;
            break;
         case "Synthwave":
            v.Meter="Twin";v.Tip="Diamond";v.WordmarkStyle="Orbit";v.SmallTicks=88;
            v.Thickness=5;v.Trail=48;v.Bevel=35;v.Lines=57;v.Strip="Lightline";
            v.Backdrop="Waves";v.Tint=93;v.BeamColor="ProgressB";v.FocusStyle="Trace";
            break;
         case "Polar":
            v.Meter="Flux";v.Tip="Spark";v.WordmarkStyle="Pulse";v.SmallTicks=112;
            v.Thickness=6;v.Trail=53;v.Bevel=16;v.Lines=28;v.Strip="Fluid";
            v.Backdrop="Aurora";v.Stars=true;v.Tint=95;v.Marker="Line";v.ProgressHeight=4;
            break;
         case "Parallax":
            v.Meter="Spectrum";v.Tip="Blade";v.WordmarkStyle="Vector";v.SmallTicks=64;
            v.Thickness=6;v.Trail=30;v.Bevel=26;v.Lines=62;v.Strip="Line";v.Rows="Alternating";
            v.BeamColor="Accent";v.FocusStyle="Line";v.Marker="Square";v.ProgressHeight=5;
            break;
         case "Tangerine":
            v.Meter="Flux";v.Thickness=8;v.Tip="Spark";v.SmallTicks=96;v.Trail=43;
            v.Bevel=20;v.Lines=60;v.Tint=96;v.WordmarkStyle="Vector";v.BeamColor="Accent";
            break;
         case "Afterburn":
            v.Meter="Vector";v.Thickness=10;v.Tip="Blade";v.SmallTicks=96;v.Trail=31;
            v.Backdrop="Halo";v.Bevel=34;v.Lines=36;v.Tint=94;v.WordmarkStyle="Bolt";
            v.Marker="Line";v.Strip="Lightline";v.ProgressHeight=6;
            break;
         case "Copper":
            v.Meter="Spectrum";v.Thickness=6;v.SmallTicks=80;v.Tip="Diamond";v.Trail=34;
            v.WordmarkStyle="Prism";v.Bevel=16;v.Lines=30;v.Marker="Square";
            v.Strip="Fluid";v.ProgressHeight=5;v.FocusStyle="Line";v.Rows="Alternating";
            break;
         case "Sundown":
            v.Meter="Halo";v.Thickness=7;v.SmallTicks=72;v.Tip="Spark";v.Trail=44;
            v.WordmarkStyle="Orbit";v.Backdrop="Waves";v.Bevel=26;v.Tint=92;v.Lines=42;
            v.Strip="Line";v.ProgressHeight=6;v.BeamColor="ProgressB";
            break;
         case "Citrus":
            v.Meter="Reactor";v.Thickness=12;v.Tip="Blade";v.SmallTicks=84;v.Trail=27;
            v.WordmarkStyle="Bolt";v.Strip="Steps";v.Bevel=18;v.Marker="Slant";v.Light=91;
            v.BeamColor="Accent";v.Tint=95;v.FocusStyle="Trace";v.Lines=27;
            break;
         case "Eclipse":
            v.Meter="Eclipse";v.Thickness=6;v.SmallTicks=72;v.Tip="Diamond";v.Trail=38;
            v.ActiveShare=64;v.Intro=2;
            v.Backdrop="Starfield";v.Bevel=16;v.Lines=38;v.Tint=93;v.WordmarkStyle="Eclipse";
            v.Cards="Lunar";v.Marker="Line";v.Echo=true;v.Strip="Transit";v.ProgressHeight=3;v.FocusStyle="Trace";
            v.Strength=88;v.Stars=true;v.Light=96;v.Luster=82;v.Channel=93;
            v.Copy["Tagline"]="ECLIPSE";
            v.Copy["Heading"]="VOLTAGE OFFSETS";
            v.Copy["IdleNote"]="Waiting for CPU readback";
            v.Copy["Ready"]="Verified";
            v.Copy["Complete"]="Profile verified";
            v.Parts["Table"]=new Placement(46,125){Size=93};
            v.Parts["Gauge"]=new Placement(726,94){Size=110};
            v.Parts["Logo"]=new Placement(46,23){Size=119};
            v.Parts["Wordmark"]=new Placement(119,29);
            v.Parts["Badge"]=new Placement(268,39);
            v.Parts["Hardware"]=new Placement(810,27);
            v.Parts["Rail"]=new Placement(54,705);
            v.ScaleText=103;v.ScaleDigits=102;v.ScaleFigure=103;
            break;
        }
        v.StartAngle=0;v.Reverse=false;
        return v;
    }
    public void Arrange(string value){
        Parts=DefaultParts();
        if(value=="Mirrored"){Parts["Table"].X=508;Parts["Gauge"].X=50;}
        if(value=="Focus"){Parts["Table"].Visible=false;Parts["Gauge"].Size=112;Parts["Gauge"].X=398;Parts["Gauge"].Y=71;Parts["Hardware"].Visible=false;Parts["Badge"].Visible=false;}
        if(value=="Compact"){Parts["Table"].X=151;Parts["Table"].Y=162;Parts["Table"].Size=85;Parts["Gauge"].X=787;Parts["Gauge"].Y=162;Parts["Gauge"].Size=85;Parts["Rail"].Size=85;Parts["Rail"].X=140;Parts["Rail"].Y=665;}
    }
    public void Palette(string name){
        Colors=new Design().Colors; Name=name;
        string[] map={"Night","Deep","Aurora","Iris","Horizon","Surface","Rim","Rule","Ink","Muted","Brand","LogoA","LogoB","P","E","Cache","Request","Readback","Waiting","Accepted","Passed","Focus","ProgressA","ProgressB","Track","Number","OuterGlow","BarA","BarB","Footer","Accent"};
        string palette=name switch {
        "Lagoon"=>"021311 072B2B 30FFD6 00999D 3EA6CE 0E282E A1FCE8 7BBABB E6FFF8 94BEBF F3FFF9 76FFF0 20B99D 69EED7 91CFFF F6CD8B E3FBFC F4FFF8 80A4A8 75DDFD 82FFCD 17D6CA 219FC4 85FDC2 245652 E6FFF0 2AD5C5 00ABBB 7CFFCE B2DED2 80F4D1",
        "Ember"=>"10060D 2D1119 F46F28 B7095C FFAB35 29131E F2906B D7A295 FFF3ED D9ABB1 FFF9F0 FFB552 FF596E FFA35D FF8DAE FFDC88 FFE9E4 FFFFFA BD8C92 FFB482 FFE293 FE8346 F04B64 FFE465 643542 FFF8F1 FF7843 FF4265 FFC654 FFCEBD FFE08C",
        "Ultraviolet"=>"0B031E 210D38 E646F8 5926FB 5490FF 1C1238 B9A9FF 907DE6 FAF2FF BCADDF FFFFFF FF8BE9 7B68FF DF8EFF 90BFFF FFACAE FBE2FF FEEDFF 9E90BD D696FF 81FFEA CB78FF 8184FF FB88ED 483276 FFF5FF BF6BFF 8E6BFF FF8CD8 E1C8F7 FF9BF3",
        "Monochrome"=>"090A0D 16181A 9AA5AE 59616F 7A8790 17191D B5B8BE C7CCD1 F4F6FA B6BBBF F8FAFD B6C0C7 F7F9FB E3E5E7 B5C1CE D6D0BE F5F6F7 FFFFFF 8A9199 D5D8DD F0F4F5 ABB1BC 929BA6 FFFFFF 40454F F9FAFB DCE0E6 838B99 F5F8FB E4EAF0 FFFFFF",
        "Daybreak"=>"D9EAF8 D6D7F7 44D9DD A187F6 87BAFC F4FAFF FFFFFF 5A7299 101D3E 3D5373 142241 016F8A 4535A6 006897 5E37BA A84606 132947 152241 56647A 054DA2 00695A 2C7BA0 4734C1 008777 9AAFCD 152241 269AC8 482DBC 00826F 163961 064D6F",
        "Ion"=>"030B08 0A2015 B5FF19 00D575 078766 0A1B13 9DBF83 4C876E F0FFEB 9EBCA9 F5FFFC DAFF2D 12E284 CBFF58 44F8BA FFF3A1 D2F8DF F3FFF5 81A18C 62F9CF C0FF63 62FF6B 00DC83 D9FF20 20472A FAFFF2 7FFF18 00D68C DDFF30 B6ECD2 55FFF1",
        "Velocity"=>"0D040C 280A20 FF004C 5038FF FD064D 20091A FF6480 B9536D FFECF2 E9A5BA FFF6FB FF004D FF8043 FF496D 86D7FF FFB274 FFCBD9 FFF4FC B98098 FF7F93 41F5FF F61755 FF074D FF385A 582130 FFF7F9 FF0048 FF0F60 FF4A29 FFC6DF 51F4FF",
        "Solstice"=>"0C0903 251C09 FFA300 FF5F0D FFFF8C 1D170B FFCE64 A57C34 FFF3CF E1CAA1 FFFDEF FFE971 F0830F FFD855 FFF4C0 FF9337 F8E6BA FFFFF8 C7AA6C FFC462 FFF899 FFB31B FF7514 FFF138 513612 FFFFF2 FFA20A FF7100 FFF13D F6DAAA FFFFF4",
        "Synthwave"=>"0F0319 280A33 FF209D 2F41FF 03CAFF 1A0A2D ED85FF 934FA5 FFF3FF D4AADF FFE9FF FF2AAB 07E6FF FF4EBB 33F5FC FFB4E2 FFD2F7 FFFFFF 916CAA FF71CC 42FFE9 F625D0 11DFF6 FF1DAD 472055 FFFFFF FF19C1 11E4FF FF25AE EBC5FD 40FFF8",
        "Polar"=>"02051C 081235 136CFF 4038F5 88DFFF 06102B 77A9FF 395DAB ECF6FF 93ADDA F6FAFF 1683FF B6F6FF 6BACFF 8CE8FF A69BFF B6CCFF F7FBFF 849CCB 79A0FF B3F1FF 2468FF 2E3EFF 71E6FF 192F64 F8FBFF 1768FF 334CFF 68E6FF BCE2FF E1FAFF",
        "Parallax"=>"020910 101625 FF642B 007EFF 169AB3 091929 47DFFF 3F7D9C F1FAFF A4BAC9 FFFBEB 36EEFF FF6220 46EBFF FF894C FFDD7E C2E6F5 F1F8FF 82A4B9 68F5FF FFAD51 00ABED 19CFEE 03F2FF 114052 F4FDFF 00CEFA FF691F 36FAFF B9D9EA FF661D",
        "Tangerine"=>"080501 231005 FF6600 FF8020 F25907 180E08 FF9D50 925731 FFF3E7 D4AE8B FFF9F0 FF8A17 F95C00 FF932E FFC264 FFB08B FFDAC1 FFF3EA B49377 FFAC4A FFD988 FF7900 F94B00 FF9820 472514 FFF7ED FF6100 FF5D00 FFA831 FFDEBB FFC364",
        "Afterburn"=>"0C0101 2B0803 FF3706 AE0712 FF6020 220907 FF6941 AE4431 FFF4EC ECAA96 FFF7EF FF5810 FF3308 FF802B FF5C4B FFC368 FFE1D0 FFF3ED C17B6B FF6432 FFB144 FF4900 FD2000 FF7F0F 562015 FFF9ED FF4300 FF2B0F FF8807 FFC89C FFC168",
        "Copper"=>"050A10 13222C FF762E 09465C C26C32 101C25 FFA462 5E8292 EAF3F8 9FBBC8 FFF4E9 FF863A E6571A FF9650 69DAF9 EAB482 CDE2EB FFF4ED 84A2AE EB995B 89F2F5 FC7331 E75C21 FF983D 4B3024 FFF9F5 FF802A E65420 FFB371 F0CAB0 6EDEFF",
        "Sundown"=>"100421 2A0D35 FF6700 851EFF EA2857 1B0C26 FF8059 AB517E FFF2F3 DCABD7 FFF6F4 FF8B11 FF3F6B FF9828 F785CC B8A4FF ECD5EC FFF3F9 B480A3 FFA450 FFB86B FC610C FF421F FFA21F 50203B FFF5ED FF6200 FF5380 FF8D04 FFD0B8 E5A1FF",
        "Citrus"=>"0D0D03 24220A FF8D04 7B8C09 F35700 171807 FFB045 8E813C FFF5DF D6CA98 FFFAEF FF9A02 FF6509 FF981D E9FA67 FFD57F F4E5A4 FFFFF1 AAA36F FFAB48 D3FF47 FF7A00 FF6500 FFA914 493718 FFF9EA FF7B00 FF7400 FFAD07 FFEBBF D4FF44",
        "Eclipse"=>"040609 0A1420 FF6A12 204461 FB5716 0A0E15 FF7722 71889F F6F5F2 ABC0D1 FFFBF4 FFC071 FF5B08 FF832B D4E6F9 FFB969 D2DDEB FFF9EF 859BB2 FFAD63 FFF4D9 FF7215 FF5406 FF981E 673419 FFFAF0 FF6205 FF5310 FFA232 D8E3EE FFAB58",
        _=>""};
        if(palette.Length>0){var c=palette.Split(' ');for(int i=0;i<map.Length;i++)Colors[map[i]]="#"+c[i];}
    }
    public static readonly Dictionary<string,string[]> Choices=new Dictionary<string,string[]>{
        {"Backdrop",new[]{"Grid","Aurora","Waves","Halo","Gradient","Solid","Starfield","Image"}},
        {"WordmarkStyle",new[]{"Vector","Prism","Pulse","Orbit","Bolt","Eclipse","Image"}},
        {"Meter",new[]{"Flux","Twin","Reactor","Halo","Vector","Spectrum","Eclipse","Orbit","Dial","Segments","Horizon","Number"}},
        {"Tip",new[]{"Spark","Diamond","Blade"}},
        {"BeamColor",new[]{"ProgressB","ProgressA","Accent","Passed","P","E","Cache","Number"}},
        {"Strip",new[]{"Lightline","Fluid","Steps","Line","Beads","Transit"}},
        {"Motion",new[]{"Glide","Silk","Linear","Steps"}},
        {"FocusStyle",new[]{"Trace","Glass","Line","Dot","None"}},
        {"Alignment",new[]{"Fit","Stretch"}},
        {"Rows",new[]{"Grouped","Continuous","Alternating"}},
        {"Cards",new[]{"Circuit","Glass","Tint","Bare","Lunar"}},
        {"Marker",new[]{"Slant","Pill","Square","Line","None"}},
        {"ProfileTime",new[]{"Follow manager","Custom"}}
    };
    public static readonly Dictionary<string,int[]> Ranges=new Dictionary<string,int[]>{
        {"WaitMs",new[]{0,8000}},{"ActiveShare",new[]{40,95}},{"Intro",new[]{0,15}},
        {"Roundness",new[]{0,55}},{"ScaleText",new[]{75,125}},{"ScaleDigits",new[]{72,125}},
        {"ScaleTitle",new[]{70,130}},{"ScaleFigure",new[]{70,130}},{"Tint",new[]{0,100}},
        {"Luster",new[]{0,100}},{"Light",new[]{0,100}},{"Strength",new[]{0,100}},{"Dim",new[]{0,100}},
        {"SmallTicks",new[]{14,112}},{"Thickness",new[]{2,22}},{"ProgressHeight",new[]{2,14}},
        {"Precision",new[]{0,3}},{"RowSpacing",new[]{78,100}},{"Bevel",new[]{0,42}},{"Lines",new[]{0,100}},{"Channel",new[]{0,100}},
        {"Trail",new[]{0,80}},{"TipLight",new[]{0,100}},{"StartAngle",new[]{0,359}},{"Detail",new[]{1,12}}};
    public void Validate(){
        static void Safe(string s,int n){if(s==null||s.Length>n||s.Any(char.IsControl))throw new InvalidDataException("Unsupported or excessively long theme text.");}
        if(Version!=1 || Colors==null || Copy==null || Parts==null)throw new InvalidDataException("Unsupported theme format.");
        if(MixStops!=null && (MixStops.Length<3||MixStops.Length>5||MixStops.Any(x=>x==null||x.Length!=7||x[0]!='#'||!x.Skip(1).All(Uri.IsHexDigit))))
            throw new InvalidDataException("Choose three to five valid palette colors.");
        var def=new Design();
        foreach(var kv in def.Colors){
            if(!Colors.ContainsKey(kv.Key))Colors[kv.Key]=kv.Value;
            var val=Colors[kv.Key];
            if(val==null || val.Length!=7 || val[0]!='#' || !val.Skip(1).All(Uri.IsHexDigit))throw new InvalidDataException("Check color "+kv.Key+".");
        }
        foreach(var kv in def.Copy){if(!Copy.ContainsKey(kv.Key))Copy[kv.Key]=kv.Value;Safe(Copy[kv.Key],86);}
        foreach(var kv in def.Parts){
            if(!Parts.ContainsKey(kv.Key))Parts[kv.Key]=kv.Value;
            var p=Parts[kv.Key]; if(p==null||!double.IsFinite(p.X)||!double.IsFinite(p.Y)||p.X<0||p.Y<0||p.Size<30||p.Size>180||p.Opacity<0||p.Opacity>100)
                throw new InvalidDataException("Invalid layer "+kv.Key+".");
            var b=Bounds[kv.Key];
            if(p.X+b.Width*p.Size/100>1280.01 || p.Y+b.Height*p.Size/100>800.01)throw new InvalidDataException("Layer outside the canvas: "+kv.Key);
        }
        if(Colors.Count!=def.Colors.Count || Copy.Count!=def.Copy.Count || Parts.Count!=def.Parts.Count)throw new InvalidDataException("Unknown theme fields.");
        if(!new[]{"Table","Gauge","Rail","Activity"}.Any(k=>Parts[k].Visible&&Parts[k].Opacity>0))
            throw new InvalidDataException("Keep at least one progress layer visible.");
        Safe(Name,40);
        foreach(var font in new[]{HeadingFont,TextFont,NumericFont}){
            Safe(font,100);
            if(font.Length==0 || font.IndexOfAny(new[]{'/',':','\\','#','@',',','%'})>=0)throw new InvalidDataException("Choose an installed font.");
        }
        foreach(var kv in Choices)if(!kv.Value.Contains((string)typeof(Design).GetProperty(kv.Key).GetValue(this)))throw new InvalidDataException("Unknown "+kv.Key+" option.");
        foreach(var kv in Ranges){int n=(int)typeof(Design).GetProperty(kv.Key).GetValue(this);if(n<kv.Value[0]||n>kv.Value[1])throw new InvalidDataException(kv.Key+" outside limits.");}
        if(Width!=1280 && Width!=1920 && Width!=2560)throw new InvalidDataException("Invalid output size.");
        if(Wallpaper==null||LogoPng==null||Wallpaper.Length>24000000||LogoPng.Length>2000000)throw new InvalidDataException("Theme artwork is too large.");
        if(Backdrop=="Image" && Wallpaper.Length==0)throw new InvalidDataException("Choose a background picture first.");
        if(WordmarkStyle=="Image" && LogoPng.Length==0)throw new InvalidDataException("Choose a logo first.");
    }
    public int Timing(int speed){return speed==0?0:ProfileTime=="Custom"?WaitMs:(speed==2?4000:1650);}
    // These two shortcuts use Studio's existing per-design duration.
    // The on-disk firmware speed id stays in the original range 0..2.
    public string DisplayMode(string native){
        Package.Speed(native);
        if(native=="Instant" || ProfileTime!="Custom")return native;
        return WaitMs==6000?"ExtendedPlus":WaitMs==8000?"ExtendedPlusPlus":"Custom";
    }
    public string ChooseDuration(string mode){
        string chosen=mode switch{
            "Extended+"=>"ExtendedPlus","Extended++"=>"ExtendedPlusPlus",
            "Normal"=>"Standard",_=>mode
        };
        if(chosen=="ExtendedPlus"||chosen=="ExtendedPlusPlus"){
            ProfileTime="Custom";WaitMs=chosen=="ExtendedPlus"?6000:8000;
            return "Extended";
        }
        Package.Speed(chosen);
        if(ProfileTime=="Custom" && (WaitMs==6000||WaitMs==8000))WaitMs=4000;
        ProfileTime="Follow manager";
        return chosen;
    }
    public string Json(){return JsonSerializer.Serialize(this,new JsonSerializerOptions{WriteIndented=true});}
    public static Design FromJson(string text){
        if(text.Length>28000000)throw new InvalidDataException("Theme file too large.");
        var d=JsonSerializer.Deserialize<Design>(text,new JsonSerializerOptions{MaxDepth=12});
        if(d==null)throw new InvalidDataException("Empty theme.");d.Validate();return d;
    }
    public static Design Read(string path){
        if(!File.Exists(path))return new Design();
        if(new FileInfo(path).Length>28000000)throw new InvalidDataException("Invalid theme size");
        return FromJson(File.ReadAllText(path,Encoding.UTF8));
    }
 }

 public sealed partial class Artist {
    static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;
    readonly Design t;
    readonly int[] offset;
    readonly int width,height;
    readonly double scale;
    readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
    readonly Dictionary<string,Typeface> fonts=new Dictionary<string,Typeface>();
    DrawingContext dc;
    BitmapSource background;
    bool Neon=>t.Meter=="Flux"||t.Meter=="Twin"||t.Meter=="Reactor"||t.Meter=="Halo"||t.Meter=="Vector"||t.Meter=="Spectrum";
    double Start=>-90+t.StartAngle;
    double Direction=>t.Reverse?-1:1;
    BitmapSource logo;
    BitmapSource paper;
    public static Color Parse(string s){return Color.FromRgb(Convert.ToByte(s.Substring(1,2),16),Convert.ToByte(s.Substring(3,2),16),Convert.ToByte(s.Substring(5,2),16));}
    public Artist(Design settings,int[] config,int size){
        settings.Validate();
        if(config==null||config.Length!=14 || config.Any(x=>x>0||x< -255))throw new InvalidDataException("Expected 14 offsets between -255 and 0 mV.");
        if(size<320 || size>2560 || size%8!=0)throw new InvalidDataException("Unexpected resolution");
        t=settings;offset=(int[])config.Clone();width=size;height=size*5/8;scale=size/1280.0;
        foreach(var kv in settings.Colors)colors[kv.Key]=Parse(kv.Value);
        if(t.Backdrop=="Image")paper=ReadPng(t.Wallpaper,2560);
        if(t.WordmarkStyle=="Image")logo=ReadPng(t.LogoPng,512);
        if(Totality.Enabled(t))_=Totality.Plasma(t);
        background=Raster(()=>{Backdrop();StaticParts();});
    }
    static BitmapSource ReadPng(string b64,int bound){
        byte[] bytes=Convert.FromBase64String(b64);
        if(bytes.Length<28||bytes[0]!=137||bytes[1]!=80||bytes[2]!=78||bytes[3]!=71)throw new InvalidDataException("Invalid embedded PNG");
        uint W(int i)=>((uint)bytes[i]<<24)|((uint)bytes[i+1]<<16)|((uint)bytes[i+2]<<8)|bytes[i+3];
        if(W(16)<1||W(20)<1||W(16)>bound||W(20)>bound)throw new InvalidDataException("PNG dimensions out of range");
        using var file=new MemoryStream(bytes,false);
        var bitmap=new PngBitmapDecoder(file,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad).Frames[0];
        bitmap.Freeze();return bitmap;
    }
    public static string ImportImage(string path,bool icon){
        if(!File.Exists(path)||new FileInfo(path).Length>32*1024*1024)throw new InvalidDataException("Select a local PNG or JPEG under 32 MB.");
        using var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        int a=f.ReadByte(),b=f.ReadByte(); f.Position=0;
        if(!((a==137&&b==80)||(a==255&&b==216)))throw new InvalidDataException("Choose a PNG or JPEG file.");
        var metadata=BitmapDecoder.Create(f,BitmapCreateOptions.DelayCreation|BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.None);
        int w=metadata.Frames[0].PixelWidth,h=metadata.Frames[0].PixelHeight;
        if(w<1||h<1 || w>16384 || h>16384 ||(long)w*h>72000000)throw new InvalidDataException("Choose a picture up to 72 megapixels.");
        int max=icon?512:2560;
        double factor=Math.Min(1.0,(double)max/Math.Max(w,h));
        int destW=Math.Max(1,(int)Math.Round(w*factor)),destH=Math.Max(1,(int)Math.Round(h*factor));
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
        using(var c=visual.RenderOpen())c.DrawImage(metadata.Frames[0],new Rect(0,0,destW,destH));
        var bmp=new RenderTargetBitmap(destW,destH,96,96,PixelFormats.Pbgra32);
        bmp.Render(visual);bmp.Freeze();
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
        using var ms=new MemoryStream();enc.Save(ms);
        if(ms.Length>(icon?1499980:17999980))throw new InvalidDataException("Use a smaller image.");
        return Convert.ToBase64String(ms.ToArray());
    }
    string L(string k)=>t.Copy[k];
    Color C(string k,double opacity=1){
        Color v=k.StartsWith("#")?Parse(k):colors[k];
        v.A=(byte)Math.Clamp((int)Math.Round(opacity*255),0,255);
        return v;
    }
    SolidColorBrush B(string k,double opacity=1){var b=new SolidColorBrush(C(k,opacity));b.Freeze();return b;}
    LinearGradientBrush Ramp(string a,string b,double oa=1,double ob=1,bool vertical=false){
        var x=new LinearGradientBrush(C(a,oa),C(b,ob),vertical?90:0);x.Freeze();return x;
    }
    static Pen P(Brush b,double thick=1){
        var p=new Pen(b,thick){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};p.Freeze();return p;
    }
    static Point At(double cx,double cy,double r,double deg){
        double a=deg*Math.PI/180;
        return new Point(cx+r*Math.Cos(a),cy+r*Math.Sin(a));
    }
    void Line(double x,double y,double x2,double y2,Brush b,double w=1){dc.DrawLine(P(b,w),new Point(x,y),new Point(x2,y2));}
    void Box(double x,double y,double w,double h,double rad,Brush b,Pen border=null){
        if(w>0&&h>0)dc.DrawRoundedRectangle(b,border,new Rect(x,y,w,h),rad,rad);
    }
    void Circle(double x,double y,double r,Brush b,Pen border=null){dc.DrawEllipse(b,border,new Point(x,y),r,r);}
    void Light(double x,double y,double rw,double rh,string key,double opacity){
        if(opacity<=0)return;
        var p=new RadialGradientBrush();
        p.GradientStops.Add(new GradientStop(C(key,opacity),0));
        p.GradientStops.Add(new GradientStop(C(key,opacity*.49),.42));
        p.GradientStops.Add(new GradientStop(C(key,0),1));p.Freeze();
        dc.DrawEllipse(p,null,new Point(x,y),rw,rh);
    }
    void Arc(double x,double y,double radius,double a,double sweep,Brush b,double weight){
        if(sweep<.05)return;
        sweep=Math.Min(sweep,359.97);
        var g=new StreamGeometry();
        using(var f=g.Open()){
            f.BeginFigure(At(x,y,radius,a),false,false);
            f.ArcTo(At(x,y,radius,a+sweep),new Size(radius,radius),0,sweep>180,SweepDirection.Clockwise,true,true);
        }
        g.Freeze();dc.DrawGeometry(null,P(b,weight),g);
    }
    // Each artist lives for exactly one validated design. Reuse composed
    // glyphs on preview ticks without changing the exported bitmap path.
    bool previewing;
    readonly Dictionary<(string,double,double,double,string,double,int,int,int,double),DrawingGroup> glyphs=new();
    void Type(string content,double x,double cy,double size,string key,double max,int align=0,int role=0,int weight=500,double opacity=1){
        if(previewing){
            var id=(content,x,cy,size,key,max,align,role,weight,opacity);
            if(!glyphs.TryGetValue(id,out DrawingGroup group)){
                group=FixedDrawing(()=>TextRun(content,x,cy,size,key,max,align,role,weight,opacity));
                glyphs[id]=group;
            }
            dc.DrawDrawing(group);
        }else TextRun(content,x,cy,size,key,max,align,role,weight,opacity);
    }
    void TextRun(string content,double x,double cy,double size,string key,double max,int align,int role,int weight,double opacity){
        if(string.IsNullOrEmpty(content)||max<=0)return;
        string face=role==2?t.NumericFont:role==1?t.HeadingFont:t.TextFont;
        size*=(role==2?t.ScaleDigits:role==1?t.ScaleTitle:role==3?t.ScaleFigure:t.ScaleText)*.01;
        if(role==3)face=t.HeadingFont;
        string code=face+weight.ToString(Invariant);
        if(!fonts.TryGetValue(code,out var font)){
            font=new Typeface(new FontFamily(face),FontStyles.Normal,FontWeight.FromOpenTypeWeight(weight),FontStretches.Normal);
            fonts[code]=font;
        }
        var ft=new FormattedText(content,Invariant,FlowDirection.LeftToRight,font,size,B(key,opacity),scale);
        double mult=Math.Min(1.0,Math.Min(max/Math.Max(1,ft.WidthIncludingTrailingWhitespace),size*1.57/Math.Max(1,ft.Height)));
        double left=x-(align==1?.5:align==2?1:0)*ft.WidthIncludingTrailingWhitespace*mult;
        dc.PushTransform(new TranslateTransform(left,cy-ft.Height*mult/2));
        dc.PushTransform(new ScaleTransform(mult,mult));
        dc.DrawText(ft,new Point(0,0));dc.Pop();dc.Pop();
    }
    void Layer(string name,Action draw){
        var p=t.Parts[name];
        if(!p.Visible || p.Opacity==0)return;
        dc.PushTransform(new TranslateTransform(p.X,p.Y));
        dc.PushTransform(new ScaleTransform(p.Size*.01,p.Size*.01));
        dc.PushOpacity(p.Opacity*.01);
        draw();
        dc.Pop();dc.Pop();dc.Pop();
    }
    BitmapSource Raster(Action draw){
        var v=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
        TextOptions.SetTextRenderingMode(v,TextRenderingMode.Grayscale);
        TextOptions.SetTextFormattingMode(v,TextFormattingMode.Ideal);
        using(var context=v.RenderOpen()){
            dc=context;
            dc.PushTransform(new ScaleTransform(scale,scale));
            dc.PushClip(new RectangleGeometry(new Rect(0,0,1280,800)));
            draw();dc.Pop();dc.Pop();
        }
        var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bmp.Render(v);bmp.Freeze();return bmp;
    }
    void Picture(BitmapSource image,double x,double y,double w,double h,bool cover){
        if(image==null)return;
        double k=cover?Math.Max(w/image.PixelWidth,h/image.PixelHeight):Math.Min(w/image.PixelWidth,h/image.PixelHeight);
        double rw=image.PixelWidth*k,rh=image.PixelHeight*k;
        dc.PushClip(new RectangleGeometry(new Rect(x,y,w,h)));
        dc.DrawImage(image,new Rect(x+(w-rw)/2,y+(h-rh)/2,rw,rh));dc.Pop();
    }
    void Ribbon(string key,double x,double y,double rotation,double factor,double strength,bool wide){
        dc.PushTransform(new TranslateTransform(x,y));
        dc.PushTransform(new RotateTransform(rotation));
        dc.PushTransform(new ScaleTransform(factor,factor));
        var bez=new StreamGeometry();
        using(var f=bez.Open()){
            f.BeginFigure(new Point(-1460,175),false,false);
            f.BezierTo(new Point(-520,-360),new Point(-351,209),new Point(0,0),true,true);
            f.BezierTo(new Point(340,-205),new Point(530,-160),new Point(1420,153),true,true);
        }
        bez.Freeze();
        for(int i=18;i>=1;i--){
            double yshift=i*2.6;
            dc.PushTransform(new TranslateTransform(0,yshift));
            dc.DrawGeometry(null,P(B(key,(.009+.037*Math.Pow(1-i/19.0,2))*strength),(.85+i*i*.60)*(wide?1.34:.9)),bez);
            dc.Pop();
        }
        for(int n=1;n<17;n++){
            dc.PushTransform(new TranslateTransform(n*5,n*2.5));
            dc.DrawGeometry(null,P(B(key,(.12-n*.006)*strength),n==1?2:.72),bez);dc.Pop();
        }
        dc.DrawGeometry(null,P(B(key,.80*strength),1.45),bez);
        dc.Pop();dc.Pop();dc.Pop();
    }
    bool Circuit=>t.Cards=="Circuit";
    bool Lunar=>t.Cards=="Lunar";
    bool Eclipse=>t.Meter=="Eclipse";
    static StreamGeometry Poly(params double[] p){
        var g=new StreamGeometry();
        using(var ctx=g.Open()){
            ctx.BeginFigure(new Point(p[0],p[1]),true,true);
            for(int i=2;i+1<p.Length;i+=2)ctx.LineTo(new Point(p[i],p[i+1]),true,false);
        }
        g.Freeze();return g;
    }
    void Slant(double x,double y,double w,double h,double offset,Brush brush){
        dc.DrawGeometry(brush,null,Poly(x+offset,y,x+w+offset,y,x+w,y+h,x,y+h));
    }
    void LightStrip(double x1,double y1,double x2,double y2,string key,double peak,double weight=1.2){
        double m=t.Light*.01;
        if(t.Glow){
            Line(x1,y1,x2,y2,B(key,.037*peak*m),weight+15);
            Line(x1,y1,x2,y2,B(key,.084*peak*m),weight+7);
            Line(x1,y1,x2,y2,B(key,.18*peak*m),weight+2.5);
        }
        Line(x1,y1,x2,y2,B(key,peak),weight);
    }
    void GridBackdrop(double k){
        double brightness=t.Lines*.01;
        Light(169,420,530,546,"Horizon",.13*k);
        Light(1030,300,622,420,"Iris",.16*k);
        Light(825,782,884,144,"Aurora",.13*k);
        if(brightness>0){
            // A distant luminous grid, denser at the vanishing point.
            for(int x=0;x<=1280;x+=64)Line(x,0,x,480,B("Horizon",.095*k*brightness),.8);
            for(int y=24;y<475;y+=48)Line(0,y,1280,y,B("Horizon",.1*k*brightness),.8);
            double vanish=451;
            for(int x=-19;x<=19;x++){
                Line(640+15*x,vanish,640+112*x,802,B("Horizon",(x%4==0?.38:.24)*brightness*k),.85);
            }
            for(int n=0;n<=20;n++){
                double y=vanish+(815-vanish)*Math.Pow((n+1)/21.0,2.25);
                Line(0,y,1280,y,B("Horizon",(.16+.14*n/20.0)*brightness*k),.78);
            }
            for(int x=64;x<1280;x+=192)for(int y=24;y<475;y+=144){
                Line(x-3,y,x+3,y,B("Rim",.4*brightness),1);
                Line(x,y-3,x,y+3,B("Rim",.4*brightness),1);
            }
        }
        if(!t.Traces)return;
        for(int side=0;side<2;side++){
            if(side==1){dc.PushTransform(new TranslateTransform(1280,800));dc.PushTransform(new ScaleTransform(-1,-1));}
            string key=side==0?"Aurora":"Iris";
            for(int i=0;i<3;i++){
                double x=17+i*8,dy=14*i;
                Line(x,0,x,121+dy,B(key,.28*k),1.0);
                Line(x,121+dy,x+94,215+dy,B(key,.25*k),1.0);
                Line(x+94,215+dy,x+94,505+dy,B(key,.12*k),1.0);
                Line(x+94,505+dy,x,599+dy,B(key,.17*k),1.0);
                Line(x,599+dy,x,800,B(key,.32*k),1.0);
            }
            LightStrip(17,24,17,121,key,.84*k,1.25);
            LightStrip(17,121,51,155,key,.84*k,1.25);
            LightStrip(25,613,25,689,key,.58*k);
            Light(17,66,39,121,key,k*.26);
            Light(24,649,36,132,key,k*.15);
            for(int i=0;i<7;i++)Slant(14,348+i*12,8,4,3,B(key,(.8-i*.085)*k));
            if(side==1){dc.Pop();dc.Pop();}
        }
        Line(53,95,447,95,B("Rim",.31*k));
        Line(447,95,455,87,B("Rim",.31*k));
        Line(455,87,853,87,B("Rim",.31*k));
        Line(853,87,861,95,B("Rim",.31*k));
        Line(861,95,1228,95,B("Rim",.31*k));
        for(int i=0;i<9;i++)Slant(470+i*9,84,4,6,3,B("Aurora",(.8-.073*i)*k));
        LightStrip(746,87,852,87,"Aurora",.62*k);
        LightStrip(861,95,905,95,"Aurora",.8*k);
        LightStrip(853,87,861,95,"Aurora",.86*k);
        for(int i=0;i<3;i++)Box(1204+i*10,93,5,4,0,B("Accent",(.43+i*.26)*k));
    }
    void FramePanel(double w,double h,string edge){
        double c=t.Bevel,sl=t.Luster*.01;
        var panel=Poly(1,1+c,1+c,1,w-1,1,w-1,h-1-c,w-1-c,h-1,1,h-1);
        dc.DrawGeometry(B("Surface",t.Tint*.01),null,panel);
        dc.PushClip(panel);
        Light(42,0,w*.69,h*.28,edge,.085*sl);
        Light(w-9,h-10,w*.34,h*.34,edge,.052*sl);
        if(t.Etching){
            for(int i=0;i<8;i++){
                double a=w-141+i*9;
                Slant(a,5,4,6,4,B(edge,(.12+i*.036)*sl));
            }
            Line(14,h-11,14,h-26,B("Rule",.7));
            Line(14,h-11,31,h-11,B("Rule",.7));
            Line(w-14,10,w-14,26,B("Rule",.7));
            Line(w-14,10,w-30,10,B("Rule",.7));
        }
        dc.Pop();
        dc.DrawGeometry(null,P(Ramp("Rim","Rule",.56*sl,.73*sl,true),1.15),panel);
        if(!t.Traces)return;
        double k=t.Channel*.01;
        LightStrip(1,c+1,1+c,1,edge,k,1.8);
        LightStrip(1+c,1,Math.Min(w*.35,c+89),1,edge,k,1.8);
        LightStrip(1,1+c,1,c+43,edge,k,1.8);
        LightStrip(w-1-c,h-1,w-1,h-1-c,edge,.92*k,1.75);
        LightStrip(w-1-c-68,h-1,w-1-c,h-1,edge,.92*k,1.75);
        LightStrip(w-1,h-1-c,w-1,h-1-c-35,edge,.92*k,1.75);
        if(t.Etching)for(int j=0;j<3;j++)Slant(w-161-j*9,h-6,4,5,3,B(edge,k*(.8-j*.22)));
    }
    void FluxBack(){
        double k=t.Channel*.01;
        // Interlocking concentric arcs leave gaps at the four cardinal axes.
        for(int n=0;n<4;n++){
            double start=n*90+4;
            Arc(cx,cy,176,start,82,B("Rim",.24*k),1);
            Arc(cx,cy,181,start+24,34,B("OuterGlow",.48*k),1.2);
            if(t.Etching){
                Arc(cx,cy,129,start+4,73,B("Rim",.26*k),1.25);
                Arc(cx,cy,121,start+17,46,B("Track",.7*k),1.6);
                Arc(cx,cy,125,start+3,12,B("Rim",.8*k),1.1);
            }
        }
        Light(cx,cy,140,140,"OuterGlow",.076*t.Light*.01);
        for(int i=0;i<4;i++){
            double v=i*90;
            dc.DrawLine(P(B("Rim",.85*k),1.5),At(cx,cy,161,v),At(cx,cy,179,v));
            var pos=At(cx,cy,177,v);
            Box(pos.X-2,pos.Y-2,4,4,0,B("Rim",k));
        }
        if(t.Etching){
            foreach(double sign in new[]{-1.0,1.0}){
                for(int i=0;i<5;i++)Slant(cx+sign*(183+i*4.2)-3,cy-2.5,2.3,5,2,B("Rim",(.8-i*.12)*k));
                Line(cx+sign*55,cy-67,cx+sign*72,cy-67,B("Rule",.65*k));
                Line(cx+sign*72,cy-67,cx+sign*81,cy-58,B("Rule",.65*k));
            }
            for(int i=0;i<5;i++)Box(cx-17+i*8,cy-75,4,2,0,B(i==2?"Accent":"Rim",k*(i==2?1:.72)));
        }
    }
    StreamGeometry Wedge(double from,double degrees,double clockwise){
        var geo=new StreamGeometry();
        using(var v=geo.Open()){
            v.BeginFigure(new Point(cx,cy),true,true);
            v.LineTo(At(cx,cy,201,from),false,false);
            v.ArcTo(At(cx,cy,201,from+degrees*clockwise),new Size(201,201),0,degrees>180,
                clockwise>0?SweepDirection.Clockwise:SweepDirection.Counterclockwise,false,false);
        }
        geo.Freeze();return geo;
    }
    void Reactor(Brush brush){
        int n=84;
        for(int j=0;j<n;j++){
            double v=j*360.0/n+Start;
            double height=(j%7==0?4:0)+t.Thickness*.54;
            var pen=new Pen(brush,6.4);pen.Freeze();
            dc.DrawLine(pen,At(cx,cy,145-height,v),At(cx,cy,145+height,v));
        }
    }
    // A frozen full ring is revealed by a single angular mask. The settled
    // pixels stay invariant while the continuously moving head crosses them.
    DrawingGroup litRing;
    DrawingGroup beamOff,beamOn;
    DrawingGroup FixedDrawing(Action draw){
        DrawingContext saved=dc;
        var group=new DrawingGroup();
        try{using(var context=group.Open()){dc=context;draw();}}
        finally{dc=saved;}
        group.Freeze();return group;
    }
    void Fins(Brush b){
        for(int i=0;i<96;i++){
            double a=Start+3.75*i,span=(i%8==0?3:0)+t.Thickness*.62+2;
            var u=At(cx,cy,145-span,a-1.45);
            var v=At(cx,cy,145+span,a+1.45);
            var w=At(cx,cy,145+span,a+3.40);
            var x=At(cx,cy,145-span,a+.50);
            dc.DrawGeometry(b,null,Poly(u.X,u.Y,v.X,v.Y,w.X,w.Y,x.X,x.Y));
        }
    }
    void Bloom(double radius,string tint,double strength){
        if(!t.Glow || strength<=0 || t.Light==0)return;
        double falloff=24+Math.Min(8,t.Thickness*.62),end=radius+falloff;
        var aura=new RadialGradientBrush{Center=new Point(.5,.5),GradientOrigin=new Point(.5,.5),RadiusX=.5,RadiusY=.5};
        double peak=strength*t.Light*.01;
        foreach(double n in new[]{-1d,-.78,-.52,-.30,-.16,0,.16,.30,.52,.78,1}){
            double a=Math.Exp(-Math.Abs(n)*4.25)*(1-Math.Abs(n)*Math.Abs(n));
            aura.GradientStops.Add(new GradientStop(C(tint,peak*a),(radius+falloff*n)/end));
        }
        aura.Freeze();Circle(cx,cy,end,aura);
    }
    void LitBand(){
        const double r=145;
        double width=t.Thickness;
        var grad=new LinearGradientBrush{MappingMode=BrushMappingMode.Absolute,StartPoint=new Point(cx-136,cy+70),EndPoint=new Point(cx+143,cy-60)};
        grad.GradientStops.Add(new GradientStop(C("ProgressA"),0));
        grad.GradientStops.Add(new GradientStop(C("ProgressB"),1));
        grad.Freeze();
        double g=t.Light*.01;
        Bloom(r,"OuterGlow",.94);
        if(t.Glow)Circle(cx,cy,r,null,P(B("OuterGlow",.19*g),width+6));
        if(t.Meter=="Reactor" || t.Meter=="Vector"){
            if(t.Meter=="Reactor")Reactor(grad);else Fins(grad);
            Circle(cx,cy,r,null,P(B("ProgressB",.94),1.7));
            Circle(cx,cy,r,null,P(B("#FFFFFF",.82),.82));
            Circle(cx,cy,131,null,P(B("ProgressA",.95),1.5));
            if(t.Meter=="Vector")Circle(cx,cy,156,null,P(B("ProgressB",.84),1));
        }else if(t.Meter=="Twin"){
            double sep=Math.Clamp(width*.6+2.2,4.3,10.8);
            double strand=Math.Max(2,width*.70);
            Bloom(r-sep,"ProgressA",.85);
            Bloom(r+sep,"ProgressB",.72);
            Circle(cx,cy,r,null,P(B("Night",.85),2*sep-strand));
            Circle(cx,cy,r+sep,null,P(B("ProgressB"),strand));
            Circle(cx,cy,r-sep,null,P(B("ProgressA"),strand));
            Circle(cx,cy,r+sep,null,P(B("#FFFFFF",.84),1.05));
            Circle(cx,cy,r-sep,null,P(B("#FFFFFF",.70),1.05));
        }else{
            Circle(cx,cy,r,null,P(grad,width));
            Circle(cx,cy,r,null,P(B("#FFFFFF",.39+.004*t.Luster),Math.Max(1.15,width*.27)));
            Circle(cx,cy,r-width*.5-5.3,null,P(B("ProgressB",.80),1.15));
            if(t.Meter=="Halo"){
                Circle(cx,cy,155,null,P(B("ProgressA",.98),2.15));
                Circle(cx,cy,124,null,P(B("ProgressB",.74),1.4));
                for(int i=0;i<8;i++)Arc(cx,cy,132,Start+45*i+2,32,B("Accent",.94),1);
            }else if(t.Meter=="Spectrum"){
                Bloom(129,"Accent",.78);
                Circle(cx,cy,129,null,P(B("Accent"),3.7));
                Circle(cx,cy,129,null,P(B("#FFFFFF",.76),1.05));
                for(int i=0;i<48;i++){
                    double a=Start+i*7.5;
                    Arc(cx,cy,155,a+1.5,4.5,B(i%4==0?"Accent":"ProgressB",.91),2.7);
                }
            }
        }
        if(t.Ticks){
            var major=P(B("ProgressB",1),2.1);var minor=P(B("ProgressB",.92),1.25);
            for(int j=0;j<t.SmallTicks;j++){
                double v=Start+j*360.0/t.SmallTicks;
                bool big=(j%Math.Max(1,t.SmallTicks/8))==0;
                dc.DrawLine(big?major:minor,At(cx,cy,big?163:167,v),At(cx,cy,171,v));
            }
        }
    }
    void FluxBase(double from,double degrees,double sign){
        if(degrees<.00001)return;
        litRing??=FixedDrawing(LitBand);
        bool cut=degrees<359.99999;
        if(cut)dc.PushClip(Wedge(from,degrees,sign));
        dc.DrawDrawing(litRing);
        if(cut)dc.Pop();
    }
    // The opacity runs continuously along the tail's chord. No joins
    // between short arcs, and no independent counter-rotating indicator.
    void Streak(double r,double angle,double sign,double length,string key,double alpha,double width){
        if(length<.04||alpha<=0)return;
        double tail=angle-sign*length;
        var path=new LinearGradientBrush{MappingMode=BrushMappingMode.Absolute,StartPoint=At(cx,cy,r,tail),EndPoint=At(cx,cy,r,angle)};
        path.GradientStops.Add(new GradientStop(C(key,0),0));
        path.GradientStops.Add(new GradientStop(C(key,.06*alpha),.31));
        path.GradientStops.Add(new GradientStop(C(key,.44*alpha),.74));
        path.GradientStops.Add(new GradientStop(C(key,alpha),1));
        path.Freeze();
        Arc(cx,cy,r,sign>0?tail:angle,length,path,width);
    }
    void Comet(double from,double degrees,double sign,double fade){
        const double r=145;
        double angle=from+degrees*sign,g=t.TipLight*.01*fade;
        double length=Math.Min(degrees,t.Trail);
        string tint=t.BeamColor;
        bool twin=t.Meter=="Twin";
        double sep=twin?Math.Clamp(t.Thickness*.6+2.2,4.3,10.8):0;
        if(t.Glow)Streak(r+sep,angle,sign,length,tint,g*.51,t.Thickness+5);
        Streak(r+sep,angle,sign,length,"#FAFFFF",g*.93,Math.Max(1,t.Thickness*.53));
        if(twin)Streak(r-sep,angle,sign,length,"#FFFFFF",g*.89,Math.Max(1,t.Thickness*.45));
        if(t.Echo && length>0){
            Streak(119,angle,sign,Math.Min(43,length),"ProgressB",g,2.35);
            Streak(115,angle,sign,Math.Min(17,length*.6),"Accent",g,1.55);
            var dot=At(cx,cy,119,angle);
            Circle(dot.X,dot.Y,1.7,B(tint,g));
        }
        if(!t.Indicator)return;
        var p=At(cx,cy,r,angle);
        if(t.Glow && g>0){
            Light(p.X,p.Y,26,26,tint,.81*g);
            Light(p.X,p.Y,15,15,tint,g);
            Light(p.X,p.Y,7,7,"#F2FFFF",.90*g);
        }
        var a=At(cx,cy,162,angle-1.6);var b=At(cx,cy,162,angle+1.6);var u=At(cx,cy,156,angle);
        dc.DrawGeometry(B("Accent"),null,Poly(u.X,u.Y,a.X,a.Y,b.X,b.Y));
        if(t.Tip=="Spark"){
            dc.DrawLine(P(B(tint,.90),1.15),At(cx,cy,126,angle),At(cx,cy,154,angle));
            var f=At(cx,cy,r,angle-sign*5);var q=At(cx,cy,r,angle+sign*3.3);
            dc.DrawLine(P(B("#F8FFFF",.94),1.45),f,q);
            Circle(p.X,p.Y,4.65,B(tint));Circle(p.X,p.Y,3.15,B("#FFFFFF"));
            var d=At(cx,cy,126,angle);Circle(d.X,d.Y,1.9,B("Accent"));
        }else if(t.Tip=="Blade"){
            dc.DrawLine(P(B(tint),5.5),At(cx,cy,132,angle),At(cx,cy,154,angle));
            dc.DrawLine(P(B("#FFFFFF"),2.1),At(cx,cy,131,angle),At(cx,cy,155,angle));
        }else{
            dc.PushTransform(new RotateTransform(angle,p.X,p.Y));
            dc.DrawGeometry(B("#FFFFFF"),P(B(tint),1.8),Poly(p.X,p.Y-6,p.X+sep+4,p.Y,p.X,p.Y+6,p.X-sep-4,p.Y));
            dc.Pop();
        }
    }
    void Flux(double progress,double finish){
        double angle=Start,sign=Direction,arc=360*progress;
        FluxBase(angle,arc,sign);
        // Both strands and the trailing light dock at the same reference.
        double k=Math.Clamp(finish,0,1);
        double gain=1-k*k*(3-2*k);
        Comet(angle,arc,sign,gain);
    }
    static double Smooth(double u){
        u=Math.Clamp(u,0,1);
        return u*u*(3-2*u);
    }
    // Everything below is cosmetic. The renderer reaches this phase only
    // after the normal success and receipt checks release the last event.
    static double Settle(double k){
        // Short anticipation, quick recoil, then one small correction.
        return 1-.064*Smooth(k/.155)+.134*Smooth((k-.155)/.164)
                -.084*Smooth((k-.319)/.174)+.014*Smooth((k-.493)/.185);
    }
    void Latch(double k){
        double strength=t.Light*.01;
        double hit=Smooth((k-.115)/.105)*(1-Smooth((k-.22)/.50));
        double reach=Smooth((k-.10)/.74);
        double close=Smooth(k/.194);
        double exit=Smooth((k-.53)/.44);
        double rest=Smooth((k-.1)/.39);
        bool circle=t.Meter!="Horizon"&&t.Meter!="Number";
        if(circle){
            double a0=Start;
            // Two castings close at the actual start angle. The short
            // reflected wave stays clear of the readout and outside ticks.
            if(k<.72){
                for(int side=-1;side<=1;side+=2){
                    double a=a0+side*(1-close)*18;
                    double opacity=Smooth(k/.085)*(1-Smooth((k-.25)/.31));
                    double start=a+(side>0?.8:-6.8);
                    Arc(cx,cy,156,start,6,B("ProgressB",opacity),3.7);
                    Arc(cx,cy,156,start,6,B("#FFFFFF",opacity),1.05);
                }
                if(t.Glow){
                    var p=At(cx,cy,145,a0);
                    Light(p.X,p.Y,32,32,"ProgressB",.85*strength*hit);
                    Light(p.X,p.Y,14,14,"#FFFFFF",.93*strength*hit);
                }
            }
            for(int i=0;i<4;i++){
                double angle=a0+90*i;
                if(k<.97){
                    double rad=157+24*reach,alpha=Smooth((k-.12)/.11)*(1-exit);
                    // The moving crests stop short of one another. No
                    // full-screen flash, even with a bright custom palette.
                    double sweep=6+32*reach;
                    Arc(cx,cy,rad,angle-sweep/2,sweep,B("ProgressB",.85*alpha),3.1-1.55*reach);
                    Arc(cx,cy,rad,angle-sweep/2,sweep,B("#FFFFFF",.75*alpha),.83);
                    if(t.Glow && hit>.01)Arc(cx,cy,rad,angle-sweep/2,sweep,B("OuterGlow",hit*.17*strength),7.8);
                }
                var p=At(cx,cy,176,angle);
                Arc(cx,cy,176,angle-6*rest,12*rest,B("Passed",.86*rest),1.8);
                Box(p.X-2.15,p.Y-2.15,4.3,4.3,0,B("Passed",rest));
            }
        }
        // Draw the confirmation stroke by arc length, with a small
        // overshoot on the badge. Retain the final 100% for handoff.
        double land=Smooth((k-.12)/.39);
        if(land<=0)return;
        double y=cy+53;
        double scale=.67+.45*land-.12*Smooth((k-.51)/.31);
        double spread=Smooth((k-.22)/.53);
        dc.PushOpacity(land);
        if(t.Glow){
            Light(cx,y,39,31,"Passed",(.23+.31*hit)*strength);
            if(hit>.01)Light(cx,y,19,19,"ProgressB",.52*hit*strength);
        }
        for(int side=-1;side<=1;side+=2){
            double x1=cx+side*24,x2=cx+side*(24+37*spread);
            Line(x1,y,x2,y,B("Passed",.82),1.45);
            for(int i=0;i<3;i++){
                double x=x2+side*(5+4*i);
                Line(x-1,y+2,x+1,y-2,B("ProgressB",spread*(.92-i*.25)),1.45);
            }
        }
        dc.PushTransform(new ScaleTransform(scale,scale,cx,y));
        var edge=Poly(cx-9,y-15,cx+9,y-15,cx+18,y,cx+9,y+15,cx-9,y+15,cx-18,y);
        dc.DrawGeometry(B("Surface",.95),P(B("Passed",.94),1.6),edge);
        var stroke=P(B("Passed"),3.1);
        double check=Smooth((k-.265)/.44);
        double s1=Math.Min(1,check/.343),s2=Math.Clamp((check-.343)/.657,0,1);
        if(s1>0)dc.DrawLine(stroke,new Point(cx-7.2,y-.1),new Point(cx-7.2+5*s1,y-.1+5*s1));
        if(s2>0)dc.DrawLine(stroke,new Point(cx-2.2,y+4.9),new Point(cx-2.2+9.6*s2,y+4.9-10*s2));
        dc.Pop();dc.Pop();
    }
    void Beam(double progress){
        double h=t.ProgressHeight,dy=h*.55;
        if(beamOff==null){
            DrawingGroup Bars(Brush brush)=>FixedDrawing(()=>{
                for(int j=0;j<84;j++){
                    double x=j*1172.0/84;
                    Slant(x,6-h/2,Math.Max(5,11.7-dy*.28),h,dy,brush);
                }
            });
            var grad=new LinearGradientBrush(C("BarA"),C("BarB"),new Point(0,6),new Point(1172,6)){MappingMode=BrushMappingMode.Absolute};grad.Freeze();
            beamOff=Bars(B("Track",.9));beamOn=Bars(grad);
        }
        dc.DrawDrawing(beamOff);
        if(progress==0)return;
        double end=progress*1172;
        dc.PushClip(new RectangleGeometry(new Rect(0,-5,end,22)));
        if(t.Glow)Line(0,6,1172,6,B("OuterGlow",t.Light*.0019),h+4);
        dc.DrawDrawing(beamOn);dc.Pop();
        if(progress<1 && t.Indicator){
            if(t.Glow)Light(end,6,37,11,"BarB",.46*t.Light/100);
            Slant(end-5,5-h/2,4,h+2,dy,B("Ink"));
        }
    }
    void Backdrop(){
        if(t.Backdrop=="Starfield"){Starfield();return;}
        double k=t.Strength*.01;
        Box(0,0,1280,800,0,t.Backdrop=="Solid"?B("Night"):Ramp("Night","Deep",1,1,true));
        if(t.Backdrop=="Grid")GridBackdrop(k);
        else if(t.Backdrop=="Image"){
            Picture(paper,0,0,1280,800,true);
            Box(0,0,1280,800,0,B("Night",t.Dim*.01));
        }else if(t.Backdrop!="Solid" && t.Backdrop!="Gradient"){
            Light(84,267,658,515,"Horizon",.49*k);
            Light(1158,555,605,512,"Iris",.65*k);
            Light(1119,71,330,471,"Aurora",.37*k);
            Light(379,844,580,379,"Aurora",.19*k);
            if(t.Backdrop=="Aurora" || t.Backdrop=="Waves"){
                bool w=t.Backdrop=="Waves";
                Ribbon("Iris",988,575,w?5:-24,1.1,k,w);
                Ribbon("Horizon",249,246,w?10:61,1.05,k*.85,w);
                Ribbon("Aurora",1155,176,w?-3:-36,1.04,k,w);
                if(w)Ribbon("Aurora",290,725,-4,.96,k*.77,true);
                else Ribbon("Iris",403,738,-16,1.08,k*.7,false);
            }else{
                for(int i=0;i<16;i++){
                    Arc(927,402,354+12*i,-122+i*2,208,B(i%3==0?"Aurora":"Iris",.25*k),i%5==0?3:.8);
                }
            }
        }
        if(t.Stars){
            var rnd=new Random(7131);
            for(int i=0;i<275;i++){
                double x=rnd.NextDouble()*1280,y=rnd.NextDouble()*800;
                double a=rnd.NextDouble();
                if(i%28==0)Light(x,y,7,7,"Aurora",.33*k);
                Circle(x,y,.35+a*.83,B("Ink",(.1+.45*a)*k));
            }
        }
    }
    void Glass(double w,double h,string edge){
        if(Lunar){if(w>600)LunarPanel(w,h);return;}
        if(t.Cards=="Bare")return;
        if(Circuit){FramePanel(w,h,edge);return;}
        double r=t.Roundness,l=t.Luster*.01;
        bool glass=t.Cards=="Glass";
        if(glass){
            for(int i=5;i>0;i--)Box(-i*2,4-i,w+4*i,h+4*i,r+i*2,B("#00030E",.041*l));
        }
        var rectangle=new Rect(.9,.9,w-1.8,h-1.8);
        dc.PushClip(new RectangleGeometry(rectangle,r,r));
        Box(0,0,w,h,r,B("Surface",t.Tint*.01));
        if(glass){
            Light(0,0,w*.84,h*.60,"Rim",.18*l);
            Light(w,h,w*.69,h*.44,edge,.13*l);
            var grad=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(.5,1)};
            foreach(var a in new[]{(0d,.14),(.17,.018),(.54,.002),(1d,.05)})grad.GradientStops.Add(new GradientStop(C("Rim",a.Item2*l),a.Item1));
            Box(0,0,w,h,r,grad);
        }
        dc.Pop();
        var pen=new LinearGradientBrush{StartPoint=new Point(.02,0),EndPoint=new Point(.76,1)};
        for(int j=0;j<5;j++)pen.GradientStops.Add(new GradientStop(C(j==1?edge:"Rim",new[]{.86,.41,.18,.14,.47}[j]*l+.04),j*.25));
        Box(.9,.9,w-1.8,h-1.8,r,null,P(pen,1.8));
        if(glass){
            Box(2.5,2.5,w-5,h-5,Math.Max(0,r-2),null,P(B("Rim",.09*l),1));
            Line(r+9,1.6,w*.62,1.6,Ramp("Ink",edge,.62*l,0),1);
        }
    }

    void Logo(){
        if(t.WordmarkStyle=="Eclipse"){dc.DrawImage(EclipseIcon.Create(t),new Rect(0,-.5,54,54));return;}
        if(t.WordmarkStyle=="Image"){Picture(logo,0,0,54,53,false);return;}
        if(t.Glow)Light(24,25,49,44,"LogoA",.27*t.Light*.01);
        var ba=Ramp("LogoA","LogoB");var bb=Ramp("LogoB","LogoA",.75,1,true);
        if(t.WordmarkStyle=="Vector"){
            dc.DrawGeometry(ba,null,Poly(1,7,13,7,31,43,27,50,23,50));
            dc.DrawGeometry(bb,null,Poly(39,5,53,5,32,45,26,33));
            dc.DrawGeometry(B("LogoA"),null,Poly(18,7,31,7,24.5,19));
            Line(28,32,41,7,B("Ink",.86),1);
            Line(5,9,24,46,B("Ink",.6),1);
        }else if(t.WordmarkStyle=="Pulse"){
            Line(3,26,14,26,ba,5);Line(14,26,22,9,ba,5);Line(22,9,32,43,bb,5);Line(32,43,39,26,bb,5);Line(39,26,51,26,ba,5);
        }else if(t.WordmarkStyle=="Orbit"){
            Circle(26,26,16,null,P(ba,4));Arc(26,26,23,-82,246,bb,2.8);Circle(26,26,6,B("LogoA"));Circle(47,18,4,B("LogoB"));
        }else if(t.WordmarkStyle=="Bolt"){
            dc.DrawGeometry(ba,null,Geometry.Parse("M27,3 L45,3 32,22 45,22 15,51 22,32 8,32 Z"));
        }else{
            dc.DrawGeometry(ba,null,Geometry.Parse("M2,7 L16,7 29,32 24,48 Z"));
            dc.DrawGeometry(bb,null,Geometry.Parse("M38,5 L53,5 31,48 24,48 27,32 Z"));
            dc.DrawGeometry(B("LogoA"),null,Geometry.Parse("M22,7 L32,7 27,18 Z"));
            Line(25,47,39,7,B("Ink",.5),1);
        }
    }
    double Center(int i){
        double gap=t.Rows=="Grouped"?(i>=12?16:i>=8?8:0):0;
        double y=111+i*(t.Rows=="Grouped"?31.4:32.65)+gap;
        return 317+(y-317)*t.RowSpacing*.01;
    }
    static string CoreKind(int i)=>i<8?"P":i<12?"E":"Cache";
    const double cx=216.5,cy=234;
    string FormatCount(int n,int total)=>n.ToString("00",Invariant)+" / "+total.ToString(Invariant);
    void StaticParts(){
        Layer("Logo",Logo);
        Layer("Wordmark",()=>{
            if(Lunar){Type(L("Brand"),0,26,36,"Brand",150,0,1,680);return;}
            if(Circuit)dc.PushTransform(new SkewTransform(-10,0,0,26));
            Type(L("Brand"),0,26,Circuit?38:34,"Brand",156,0,1,740);
            if(Circuit)dc.Pop();
        });
        Layer("Badge",()=>{
            if(Lunar){LunarTag();return;}
            if(Circuit){
                dc.DrawGeometry(B("Surface",.78),P(B("Rim",.43)),Poly(9,0,179,0,179,22,170,31,0,31,0,9));
                LightStrip(0,10,9,1,"LogoA",.74);
            }else Box(0,0,179,31,15.5,B("Surface",.65),P(B("Rim",.23)));
            Type(L("Tagline"),89.5,15.5,14,"Muted",154,1,2,600);
        });
        Layer("Hardware",()=>{
            Type(L("Device"),420,14,17,"Brand",413,2,0,650);
            Type(L("Hardware"),420,40,14.5,"Muted",417,2,2,500);
        });
        Layer("Signature",()=>Type(L("Sign"),166,17,15,"Accent",328,1,0,600));
        Layer("Table",()=>{
            Glass(722,559,"P");
            if(Lunar)OrbitGlyph(39,36);
            if(Circuit && t.Etching){for(int i=0;i<3;i++)Slant(31+7*i,27,4,17,6,B("P",1-.23*i));}
            Type(L("Heading"),(Circuit && t.Etching)||Lunar?66:30,36,Circuit||Lunar?22.5:25,"Ink",431,0,1,640);
            Type(L("Unit"),690,36,14,"Muted",169,2,2,600);
            if(t.ColumnLabels){
                Type(L("Target"),32,74,13.5,"Muted",148,0,2,600);
                Type(L("Wanted"),324,74,13.5,"Muted",126,2,2,600);
                Type(L("Read"),520,74,13.5,"Muted",169,2,2,600);
                Type(L("State"),564,74,13.5,"Muted",127,0,2,600);
            }
            if(t.GuideLines)Line(28,92,694,92,B("Rule",.24));
            for(int i=0;i<14;i++){
                double y=Center(i);
                if(t.Rows=="Alternating" && i%2==0)Box(18,y-15*t.RowSpacing/100,686,30*t.RowSpacing/100,Circuit?0:7,B("Rim",.06));
                if(t.GuideLines && t.Rows=="Grouped" && (i==8 || i==12))
                    Line(28,(y+Center(i-1))/2,694,(y+Center(i-1))/2,B("Rule",.20));
            }
        });
        Layer("Gauge",()=>{
            Glass(433,559,"OuterGlow");
            if(Eclipse){EclipseStatic();return;}
            if(t.Glow)Light(cx,cy,223,212,"OuterGlow",(Circuit?.14:.23)*t.Light/100);
            if(t.Meter!="Number" && t.Meter!="Horizon"){
                double origin=Start,extent=360;
                if(t.Ticks){
                    for(int i=0;i<t.SmallTicks;i++){
                        double ang=origin+i*extent/t.SmallTicks;
                        bool big=(i%Math.Max(1,t.SmallTicks/8))==0;
                        dc.DrawLine(P(B("Rim",big?.74:.37),big?2:1.25),At(cx,cy,big?163:167,ang),At(cx,cy,171,ang));
                    }
                }
                if(Neon)FluxBack();
                if(t.Meter=="Reactor")Reactor(B("Track",.94));
                else if(t.Meter=="Vector")Fins(B("Track",.94));
                else if(t.Meter=="Twin"){
                    double sep=Math.Clamp(t.Thickness*.6+2.2,4.3,10.8);
                    foreach(double r in new[]{145-sep,145+sep})Circle(cx,cy,r,null,P(B("Track",.78),Math.Max(2,t.Thickness*.7)));
                }else if(t.Meter!="Segments"){
                    Circle(cx,cy,Neon?145:144,null,P(B("Track",.72),t.Thickness));
                    if(t.Meter=="Dial")for(int j=0;j<12;j++)Arc(cx,cy,132,origin+30*j+2,26,B("Rim",.47),1.5);
                }else for(int i=0;i<56;i++)dc.DrawLine(P(B("Track",.9),4),At(cx,cy,141-t.Thickness*.55,origin+i*360.0/56),At(cx,cy,148+t.Thickness*.55,origin+i*360.0/56));
                if(t.Cards=="Glass"){
                    double shine=t.Luster*.01;
                    var globe=new RadialGradientBrush{Center=new Point(.49,.46),GradientOrigin=new Point(.54,.14),RadiusX=.60,RadiusY=.60};
                    globe.GradientStops.Add(new GradientStop(C("Rim",.21*shine),0));
                    globe.GradientStops.Add(new GradientStop(C("Surface",.54),.48));
                    globe.GradientStops.Add(new GradientStop(C("Surface",.72),.78));
                    globe.GradientStops.Add(new GradientStop(C("OuterGlow",.3*shine),.93));
                    globe.GradientStops.Add(new GradientStop(C("Rim",.55*shine),1));
                    Circle(cx,cy,121,globe,P(Ramp("Rim","OuterGlow",.55,.22,true),1.3));
                    Light(cx-14,cy-85,102,32,"Rim",.16*shine);
                    Light(cx,cy+78,84,33,"OuterGlow",.20*shine);
                    Arc(cx,cy,118,-135,85,Ramp("Rim","Rim",.09,.72),1.4);
                    Arc(cx,cy,116,38,80,Ramp("ProgressA","ProgressB",.08,.42),1.7);
                }
            }else if(t.Meter=="Horizon"){
                Box(44,318,345,9,4.5,B("Track"));
                if(t.Ticks)for(int k=0;k<29;k++){double x=44+345.0*k/28;Line(x,338,x,k%7==0?348:343,B("Rim",.6),1);}
            }
            if(t.Metrics){
                if(t.GuideLines){
                    double split=Neon?459:452;
                    Line(28,split,405,split,B("Rule",.33));
                    Line(149,480,149,528,B("Rule",.16));Line(284,480,284,528,B("Rule",.16));
                }
                for(int k=0;k<3;k++)Type(L(k==0?"CountA":k==1?"CountB":"CountC"),81.5+135*k,515,15,"Muted",121,1,0,500);
            }
        });
    }
    readonly DrawingGroup[,] rowStates=new DrawingGroup[14,6];
    void DrawTable(int phase){
        int done=Math.Min(14,phase),checkedCount=Math.Clamp(phase-14,0,14);
        int focused=phase>0 && phase<28?(phase-1)%14:-1;
        Layer("Table",()=>{
            for(int i=0;i<14;i++){
                string key=Design.Keys[i];
                string kind=CoreKind(i);
                double y=Center(i);
                bool active=i==focused,verified=i<checkedCount,accepted=i<done;
                string state=verified?"Passed":accepted?"Accepted":"Waiting";
                string mark=verified?"Passed":"Focus";
                double h=30*t.RowSpacing*.01;
                void DrawRow(){
                    if(active){
                        if(Lunar&&t.FocusStyle=="Trace")LunarFocus(y,h,mark);
                        else if(t.FocusStyle=="Trace"){
                            double a=y-h/2,b=y+h/2;
                            dc.DrawGeometry(Ramp(mark,mark,.26,.065),P(B(mark,.54),.95),Poly(16,a,696,a,706,a+10,706,b,26,b,16,b-10));
                            LightStrip(16,a+1,35,a+1,mark,1,2);
                            LightStrip(688,b-1,706,b-1,mark,1,2);
                            Slant(695,y-4,2.6,8,3,B(mark,.83));
                        }
                        if(t.FocusStyle=="Glass")Box(16,y-h/2,690,h,Math.Min(9,t.Roundness),Ramp(mark,mark,.21,.065),P(B(mark,.29),1));
                        if(t.FocusStyle=="Line" || t.FocusStyle=="Glass")Box(17,y-h/2+4,3,h-8,1.5,B(mark));
                        if(t.FocusStyle=="Dot")Circle(19,y,4,B(mark));
                    }
                    if(t.Marker=="Pill")Box(33,y-5,12,10,5,B(kind));
                    if(t.Marker=="Line")Box(33,y-7,4,14,1,B(kind));
                    if(t.Marker=="Square")Box(33,y-5,10,10,1.5,B(kind));
                    if(t.Marker=="Slant"){
                        Slant(32,y-5,5.2,10,4,B(kind));Slant(40,y-5,3.0,10,4,B(kind,.52));
                    }
                    Type(L(key),t.Marker=="None"?32:58,y,16.4,"Ink",142,0,0,570);
                    Type(offset[i].ToString(Invariant),324,y,18,"Request",115,2,2,500);
                    string actual=accepted?Readback(offset[i],t.Precision):"—";
                    Type(actual,520,y,18,accepted?"Readback":"Waiting",154,2,2,560);
                    if(t.Icons){
                        if(Lunar){PhaseIcon(570,y,accepted,verified,state);}
                        else if(verified){Line(564,y,568,y+4,B(state),2.1);Line(568,y+4,576,y-5,B(state),2.1);}
                        else if(Circuit){
                            var shape=Poly(570,y-5,575,y,570,y+5,565,y);
                            dc.DrawGeometry(accepted?B(state):null,P(B(state),1.1),shape);
                        }
                        else if(accepted)Circle(570,y,4.5,B(state));
                        else Circle(570,y,4.5,null,P(B(state),1.3));
                    }
                    Type(L(state),t.Icons?587:564,y,15.5,state,t.Icons?108:129,0,0,570);
                }
                if(previewing){
                    int slot=(verified?4:accepted?2:0)+(active?1:0);
                    dc.DrawDrawing(rowStates[i,slot]??=FixedDrawing(DrawRow));
                }else DrawRow();
            }
        });
    }
    public static string Readback(int mv,int digits){
        int steps=(int)Math.Round(mv*1.024,MidpointRounding.AwayFromZero);
        return (steps*1000.0/1024.0).ToString("F"+digits,Invariant);
    }
    void DrawDial(double progress,int phase,double finish){
        string state=phase==0?"Prepare":phase<14?"Apply":phase<28?"Verify":"Ready";
        string desc=phase==0?"IdleNote":phase<14?"ApplyNote":phase<28?"VerifyNote":"Complete";
        string ink=phase>=28?"Passed":phase==0?"Muted":"Accepted";
        Layer("Gauge",()=>{
            if(Eclipse){EclipseDynamic(progress,phase,finish,state,desc,ink);return;}
            if(Circuit){
                Line(cx-116,37,cx-87,37,B("Rule",.68));
                Line(cx+87,37,cx+116,37,B("Rule",.68));
                for(int i=0;i<3;i++){
                    Slant(cx-81+i*5,32,2.5,10,4,B(ink,.42+i*.25));
                    Slant(cx+65+i*5,32,2.5,10,4,B(ink,.92-i*.25));
                }
            }else{
                Box(cx-82,22,164,33,16.5,B(ink,.1),P(B(ink,.26),1));
                if(t.Indicator){Circle(cx-61,38.5,3.3,B(ink));if(t.Glow)Light(cx-61,38.5,11,11,ink,.49);}
            }
            Type(L(state).ToUpperInvariant(),cx+(t.Indicator&&!Circuit?6:0),38,Circuit?16:13.5,ink,119,1,2,600);
            double angle=Start,sweep=360*progress;
            var grad=new LinearGradientBrush(C("ProgressA"),C("ProgressB"),new Point(-1,0),new Point(1,0));
            grad.MappingMode=BrushMappingMode.Absolute;
            grad.StartPoint=new Point(cx-120,cy+115);grad.EndPoint=new Point(cx+110,cy-108);grad.Freeze();
            if(Neon)Flux(progress,finish);
            else if(t.Meter=="Horizon"){
                if(progress>0)Box(44,318,345*progress,9,4.5,Ramp("ProgressA","ProgressB"));
                if(t.Glow)Light(44+345*progress,322,24,18,"ProgressB",.52*t.Light/100);
            }else if(t.Meter!="Number"){
                if(progress>0){
                    if(progress<1)dc.PushClip(Wedge(angle,sweep,Direction));
                    Bloom(144,"OuterGlow",.82);
                    if(t.Meter=="Segments"){
                        var stick=P(grad,4);
                        for(int i=0;i<56;i++)dc.DrawLine(stick,At(cx,cy,141-t.Thickness*.55,angle+i*360.0/56),At(cx,cy,148+t.Thickness*.55,angle+i*360.0/56));
                        Circle(cx,cy,144,null,P(B("ProgressB",.9),1.5));
                    }else{
                        Circle(cx,cy,144,null,P(grad,t.Thickness));
                        Circle(cx,cy,144,null,P(B("#FFFFFF",.68*t.Luster/100),1.28));
                        if(t.Meter=="Dial")for(int j=0;j<12;j++)Arc(cx,cy,132,angle+30*j+2,26,B("ProgressB",.87),1.5);
                    }
                    if(progress<1)dc.Pop();
                }
                if(t.Indicator){
                    var tip=At(cx,cy,144,angle+Direction*sweep);
                    if(t.Glow)Light(tip.X,tip.Y,27,27,"ProgressB",.77*t.Light/100);
                    Circle(tip.X,tip.Y,t.Thickness*.49+2,B("ProgressB"));
                    Circle(tip.X,tip.Y,t.Thickness*.30,B("#FFFFFF",.91));
                }
            }
            int n=(int)Math.Floor(progress*100+.00001);
            double k=t.FinishPulse&&progress>=1?Math.Clamp(finish,0,1):0;
            if(k>0){
                double bounce=Settle(k);
                dc.PushTransform(new ScaleTransform(bounce,bounce,cx,cy-9));
            }
            if(t.Percent||t.Meter=="Number"){
                Type(n+"%",cx,cy-9,t.Meter=="Number"?98:Circuit?76:70,"Number",t.Meter=="Number"?331:205,1,3,670);
            }else{
                Type(Math.Min(phase,28).ToString("00",Invariant)+" / 28",cx,cy,38,"Number",208,1,3,630);
            }
            if(k>0)dc.Pop();
            if((t.Percent||t.Meter=="Number") && k<.18)
                Type(Math.Min(phase,28).ToString("00",Invariant)+"  /  28",cx,cy+53,17,"Muted",150,1,2,500,1-Smooth(k/.18));
            if(k>0)Latch(k);
            Type(L(desc),cx,Neon?434:421,Neon?19:21,phase==28?"Passed":"Ink",357,1,1,600);
            if(t.Metrics){
                int d=Math.Min(phase,14),v=Math.Max(0,phase-14),cpus=Math.Min(v,8)*2+Math.Clamp(v-8,0,4)*4;
                Type(FormatCount(d,14),81.5,486,21,"Accepted",118,1,2,650);
                Type(FormatCount(v,14),216.5,486,21,"Passed",118,1,2,650);
                Type(FormatCount(cpus,32),351.5,486,21,"Ink",118,1,2,650);
            }
        });
    }
    void Rail(double progress){
        if(t.Strip=="Transit"){Transit(progress);return;}
        if(t.Strip=="Lightline"){Beam(progress);return;}
        double h=t.ProgressHeight;
        if(t.Strip=="Line"||t.Strip=="Fluid"){
            Box(0,6-h/2,1172,h,h/2,B("Track",.7));
            if(progress>0){
                dc.PushClip(new RectangleGeometry(new Rect(0,-5,1172*progress,24)));
                Box(0,6-h/2,1172,h,h/2,Ramp("BarA","BarB"));
                dc.Pop();
                if(t.Strip=="Fluid"){
                    if(t.Glow)Light(1172*progress,6,37,11,"BarB",.43*t.Light/100);
                    Circle(1172*progress,6,h*.68,B("BarB"));
                    Circle(1172*progress,6,h*.34,B("#FFFFFF",.86));
                }
            }
        }else{
            int segments=t.Strip=="Steps"?28:70;
            for(int i=0;i<segments;i++){
                double x=i*1172.0/segments;
                var color=B((i+1)<=progress*segments?(i<segments/2?"BarA":"BarB"):"Track");
                if(t.Strip=="Steps")Box(x+1,6-h/2,1172.0/segments-4,h,h/2,color);
                else Circle(x+7,6,Math.Min(h*.58,6),color);
            }
        }
    }
    // One cached layer per CPU event. Keep preview vector drawing and
    // the exported software rasterizer on the exact same timeline.
    int cachedStep=-1;DrawingGroup statusGroup,captionGroup;
    void DrawFrame(int step,double portion){
        if(step<0 || step>29 || !double.IsFinite(portion) || portion<=0 || portion>1)throw new ArgumentOutOfRangeException();
        bool eclipseEnd=step==29&&Totality.Enabled(t);
        if(eclipseEnd&&portion>=1){dc.DrawRectangle(Brushes.Black,null,new Rect(0,0,1280,800));return;}
        int phase=Math.Min(step,28);
        double fraction=Package.Sweep(t,step,portion);
        dc.DrawImage(background,new Rect(0,0,1280,800));
        if(cachedStep!=step){
            statusGroup=FixedDrawing(()=>DrawTable(phase));
            captionGroup=FixedDrawing(()=>{
                Layer("Activity",()=>{
                    string label=L("Standby");
                    if(step>0 && step<29){
                        int j=(step-1)%14;
                        label=Design.Keys[j]+"    /    "+L(step>14?"Passed":"Wanted")+"   "+offset[j].ToString(Invariant)+" mV     →     "+L("Read")+"   "+Readback(offset[j],t.Precision)+" mV";
                    }
                    if(step==29)label=L("Success");
                    Type(label,0,22,15.1,"Footer",858,0,2,500);
                });
                Layer("Handoff",()=>{
                    Type(L(step==29?"Launch":"Loading"),(t.Indicator?272:295),22,16.5,"Accent",260,2,0,620);
                    if(t.Indicator){Line(285,17,291,23,B("Accent"),2);Line(291,23,285,29,B("Accent"),2);}
                });
            });
            cachedStep=step;
        }
        dc.DrawDrawing(statusGroup);
        DrawDial(fraction,phase,step==29&&!eclipseEnd?portion:0);
        Layer("Rail",()=>Rail(fraction));
        dc.DrawDrawing(captionGroup);
        if(eclipseEnd)EclipseHandoff(portion);
    }
    public BitmapSource Frame(int step,double portion=1)=>Raster(()=>DrawFrame(step,portion));
    public DrawingImage PreviewFrame(int step,double portion=1){
        previewing=true;
        try{
            var drawing=FixedDrawing(()=>{
                dc.PushClip(new RectangleGeometry(new Rect(0,0,1280,800)));
                DrawFrame(step,portion);
                dc.Pop();
            });
            var frame=new DrawingImage(drawing);frame.Freeze();return frame;
        }finally{previewing=false;}
    }
 }

 public static class Package {
    public const int Limit=32*1024*1024;
    public const int Expanded=56*1024*1024;
    public static readonly string[] SpeedNames={"Instant","Standard","Extended"};
    public static int Speed(string s){int v=Array.IndexOf(SpeedNames,s);if(v<0)throw new InvalidDataException("Unrecognized boot speed.");return v;}
    public static double Sweep(Design d,int step,double part){
        if(step<=0)return 0;
        if(step>28 || (step==28 && part>=1))return 1;
        double p=(step-1+(d.Motion=="Steps"?1:part))/28d;
        // A single envelope over the complete revolution, never 28 restarts.
        // Visual progress cannot run ahead of the last confirmed CPU reply.
        if(d.Motion=="Glide")p-=.31*p*(1-p);
        else if(d.Motion=="Silk")p-=.028*Math.Pow(Math.Sin(Math.PI*p),2);
        return p;
    }
    public static int[] Schedule(Design d,int speed){
        int ms=d.Timing(speed);
        var times=new int[30];
        times[0]=ms*d.Intro/100;
        int active=Math.Min(ms-times[0],ms*d.ActiveShare/100);
        // Keep all extra time visible. At most 120 radial samples are
        // accepted by the existing renderer. Limit the default expansion
        // to ~2 s at 8 s so the edge continues to run at about 60 Hz.
        int maxFinish=Totality.Enabled(d) && ms>=6000?2650:5000;
        times[29]=Math.Min(maxFinish,ms-active-times[0]);
        active=ms-times[0]-times[29];
        for(int i=1;i<=28;i++)times[i]=(active*i/28)-(active*(i-1)/28);
        return times;
    }
    static readonly uint[] crc=Table();
    static uint[] Table(){
        var a=new uint[256];
        for(uint i=0;i<256;i++){uint j=i;for(int k=0;k<8;k++)j=(j>>1)^((j&1)!=0?0xedb88320u:0u);a[i]=j;}
        return a;
    }
    public static uint Checksum(byte[] b){
        uint v=0xffffffff;
        for(int i=16;i<b.Length;i++)v=crc[(v^b[i])&255]^(v>>8);
        return ~v;
    }
    public static string Hash(byte[] bytes){return Convert.ToHexString(SHA256.HashData(bytes));}
    public static string Token(Design t){return Hash(Encoding.UTF8.GetBytes((Totality.Enabled(t)?"Studio 5.2 / Solar arc\n":"Studio 5.1 / Finish\n")+t.Json())).Substring(0,32);}
    public static int FinishSpan(Design d,int delay){
        if(Totality.Enabled(d))return Totality.Duration(delay);
        if(!d.FinishPulse || !d.Parts["Gauge"].Visible || delay<210)return 0;
        return Math.Min(575,delay-Math.Clamp(delay/5,42,160));
    }
    static void WritePixels(Stream s,int[] src,int start,int count,byte[] row){
        int k=0;for(int i=start;i<start+count;i++){uint v=(uint)src[i];row[k++]=(byte)v;row[k++]=(byte)(v>>8);row[k++]=(byte)(v>>16);}
        s.Write(row,0,k);
    }
    static int Delta(BinaryWriter writer,int[] last,int[] current,int width,byte[] line,bool exact=false,int mergeGap=5){
        int spans=0;
        for(int row=0;row<current.Length;row+=width){
            // Only omit values within two levels of the last pixel actually
            // emitted. Copy that value forward so rounding can never drift.
            if(!exact)for(int p=row;p<row+width;p++){
                int a=last[p],b=current[p];
                if(a==b)continue;
                if(Math.Abs((a&255)-(b&255))<=2 && Math.Abs(((a>>8)&255)-((b>>8)&255))<=2 &&
                    Math.Abs(((a>>16)&255)-((b>>16)&255))<=2)current[p]=a;
            }
            int end=row+width,x=row;
            while(x<end){
                while(x<end && last[x]==current[x])x++;
                if(x==end)break;
                int mark=x;
                while(x<end){
                    if(last[x]!=current[x]){x++;continue;}
                    int gap=x;
                    while(x<end && last[x]==current[x] && x-gap<mergeGap)x++;
                    if(x==end || x-gap>=mergeGap){x=gap;break;}
                }
                int count=x-mark;
                if(count<1||count>width)throw new InvalidDataException("Bad raster span.");
                writer.Write(mark);writer.Write((ushort)count);
                WritePixels(writer.BaseStream,current,mark,count,line);
                spans++;
            }
        }
        return spans;
    }
    static byte[] Pack(byte[] src){
        using var stream=new MemoryStream();
        stream.Write(Encoding.ASCII.GetBytes("GUVPK001"),0,8);
        stream.Write(src,8,56);stream.Write(new byte[4],0,4);
        int[] bucket=new int[262144];
        int offset=64,literal=64;
        void Flush(){
            while(literal<offset){int n=Math.Min(128,offset-literal);stream.WriteByte((byte)(n-1));stream.Write(src,literal,n);literal+=n;}
        }
        while(offset+4<=src.Length){
            uint v=BitConverter.ToUInt32(src,offset);
            int key=(int)(unchecked(v*2654435761u)>>14);
            int p=bucket[key];bucket[key]=offset;
            if(p<64 || offset-p>65535 || BitConverter.ToUInt32(src,p)!=v){offset++;continue;}
            int len=4,dist=offset-p,max=Math.Min(131,src.Length-offset);
            while(len<max && src[p+len]==src[offset+len])len++;
            Flush();
            stream.WriteByte((byte)(128+len-4));stream.WriteByte((byte)dist);stream.WriteByte((byte)(dist>>8));
            offset+=len;literal=offset;
        }
        offset=src.Length;Flush();
        if(stream.Length>=src.Length && src.Length<=Limit)return src;
        if(stream.Length>Limit)throw new InvalidDataException("Choose a smaller resolution or simpler artwork.");
        byte[] b=stream.ToArray();BitConverter.GetBytes(b.Length-68).CopyTo(b,64);return b;
    }
    public static byte[] Unpack(byte[] b){
        if(b==null||b.Length<68||b.Length>Limit)throw new InvalidDataException("Bad theme size.");
        if(Encoding.ASCII.GetString(b,0,8)=="GUVSCN01")return b;
        if(Encoding.ASCII.GetString(b,0,8)!="GUVPK001"||BitConverter.ToUInt32(b,64)!=b.Length-68)throw new InvalidDataException("Invalid presentation data.");
        int n=BitConverter.ToInt32(b,8);
        if(n<64 || n>Expanded || n>64+44*(b.Length-68))throw new InvalidDataException("Invalid unpacked size.");
        byte[] dst=new byte[n];
        Encoding.ASCII.GetBytes("GUVSCN01").CopyTo(dst,0);Array.Copy(b,8,dst,8,56);
        int i=68,o=64;
        while(i<b.Length && o<n){
            int k=b[i++];
            if(k<128){
                if(k+1>n-o || k+1>b.Length-i)throw new InvalidDataException("Invalid data length.");
                Buffer.BlockCopy(b,i,dst,o,k+1);i+=k+1;o+=k+1;
            }else{
                int length=k-124;
                if(b.Length-i<2 || length>n-o)throw new InvalidDataException("Invalid run.");
                int dist=BitConverter.ToUInt16(b,i);i+=2;
                if(dist==0 || dist>o-64)throw new InvalidDataException("Invalid source.");
                for(int j=0;j<length;j++){dst[o]=dst[o-dist];o++;}
            }
        }
        if(i!=b.Length || o!=n)throw new InvalidDataException("Incomplete design.");
        return dst;
    }
    public static byte[] Create(Design d,int[] values,string speed,Action<int> progress){
        for(int samples=d.Detail;samples>0;samples--){
            try {return Export(d,values,speed,progress,samples);}
            catch(InvalidDataException ex) when(samples>1 && (ex.Message.StartsWith("The design exceeds") || ex.Message.StartsWith("Choose a smaller resolution"))){ }
        }
        throw new InvalidDataException("The design cannot fit. Reduce image size before trying again.");
    }
    static byte[] Export(Design d,int[] values,string speed,Action<int> progress,int samples){
        d.Validate();
        int index=Speed(speed);
        int w=d.Width,h=w*5/8;
        var work=new Artist(d,values,w);
        var schedule=Schedule(d,index);
        using var output=new MemoryStream(1024*1024*8);
        using var bw=new BinaryWriter(output,Encoding.UTF8,true);
        bw.Write(Encoding.ASCII.GetBytes("GUVSCN01"));
        bw.Write(0);bw.Write(0);
        bw.Write((ushort)w);bw.Write((ushort)h);
        bw.Write((byte)0);
        byte easing=(byte)(d.Motion=="Steps"?0:3);
        bw.Write(easing);bw.Write((byte)(d.Alignment=="Fit"?0:1));bw.Write((byte)0);
        bool totality=Totality.Enabled(d);
        bw.Write(totality?0x01000000u:Convert.ToUInt32(d.Colors["Night"].Substring(1),16));
        foreach(int v in values)bw.Write((byte)-v);
        bw.Write((byte)index);bw.Write((byte)(d.ProfileTime=="Follow manager"?0:1));
        bw.Write(schedule[0]);
        bw.Write(Convert.FromHexString(Token(d)));
        if(output.Position!=64)throw new InvalidDataException("Theme header length mismatch.");
        var prev=new int[w*h];var next=new int[w*h];var line=new byte[w*3];
        work.Frame(0).CopyPixels(prev,w*4,0);
        for(int i=0;i<prev.Length;i+=w)WritePixels(output,prev,i,w,line);
        int frames=1,spans=0;
        for(int k=1;k<30;k++){
            int ms=schedule[k];
            int parts=k==29 || ms==0 || easing==0?1:Math.Clamp((ms*(d.Meter=="Eclipse"?134:120)+500)/1000,1,samples);
            for(int sub=1;sub<=parts;sub++){
                int delay=ms*sub/parts-ms*(sub-1)/parts;
                int fade=(easing==0||delay<17)?1:Math.Clamp((delay+6)/12,1,5); 
                int span=k==29?FinishSpan(d,delay):0;
                if(span>0 || (k==29 && totality)){
                    if(totality)span=Totality.Lead(delay);
                    int pulses=totality?Math.Clamp((int)Math.Round(span*Totality.Quiet/8.4)+1,1,23):Math.Clamp((span+8)/17,8,23);
                    int previous=0;
                    for(int j=1;j<=pulses;j++){
                        double phase=totality && j<pulses ? Totality.Quiet*j/(pulses-1) : j/(double)pulses;
                        work.Frame(29,(totality?Totality.Contact:1)*phase).CopyPixels(next,w*4,0);
                        int due=(int)Math.Round(span*phase);
                        int slice=due-previous;previous=due;
                        int blend=totality&&j==pulses?Math.Clamp((slice+5)/10,1,8):Math.Clamp((slice+4)/8,1,4);
                        bw.Write((byte)29);bw.Write((byte)blend);bw.Write((ushort)slice);
                        long at=output.Position;bw.Write(0);
                        spans+=Delta(bw,prev,next,w,line,j==pulses,d.Meter=="Eclipse"?9:5);
                        long done=output.Position;output.Position=at;bw.Write((uint)(done-at-4));output.Position=done;
                        (prev,next)=(next,prev);frames++;
                    }
                    bw.Write((byte)29);bw.Write((byte)1);bw.Write((ushort)(delay-span));bw.Write(0u);
                    frames++;
                }else if(k==29 && delay>110 && easing!=0){
                    // Crossfade only the start of the final caption. Keep the
                    // remainder visible, including when the hold is long.
                    int rest=delay-90;
                    work.Frame(k).CopyPixels(next,w*4,0);
                    bw.Write((byte)k);bw.Write((byte)5);bw.Write((ushort)90);
                    long sizeAt=output.Position;bw.Write(0);
                    spans+=Delta(bw,prev,next,w,line,true,d.Meter=="Eclipse"?9:5);
                    long block=output.Position;output.Position=sizeAt;bw.Write((uint)(block-sizeAt-4));output.Position=block;
                    (prev,next)=(next,prev);
                    bw.Write((byte)29);bw.Write((byte)1);bw.Write((ushort)rest);bw.Write(0u);
                    frames+=2;
                }else{
                    double u=sub/(double)parts;
                    work.Frame(k,u).CopyPixels(next,w*4,0);
                    bw.Write((byte)k);bw.Write((byte)fade);bw.Write((ushort)delay);
                    long at=output.Position;bw.Write(0);
                    spans+=Delta(bw,prev,next,w,line,k==29,d.Meter=="Eclipse"?9:5);
                    long done=output.Position;output.Position=at;bw.Write((uint)(done-at-4));output.Position=done;
                    (prev,next)=(next,prev);frames++;
                }
                if(spans>600000 || output.Length>Expanded || frames>361)throw new InvalidDataException("The design exceeds the boot memory limit. Choose a smaller output resolution.");
            }
            progress?.Invoke(k);
        }
        if(totality)Totality.Append(bw,d,schedule[29]);
        if(output.Length>Expanded)throw new InvalidDataException("The design exceeds the boot memory limit.");
        bw.Flush();
        byte[] blob=output.ToArray();blob[20]=(byte)(frames&255);blob[23]=(byte)(frames>>8);
        BitConverter.GetBytes(blob.Length).CopyTo(blob,8);
        BitConverter.GetBytes(Checksum(blob)).CopyTo(blob,12);
        byte[] packed=Pack(blob);
        if(!Matches(packed,d,values,speed))throw new InvalidDataException("Pack validation failed.");
        return packed;
    }
    public static bool Matches(byte[] b, Design t,int[] offsets,string speed){
        b=Unpack(b);
        if(b==null||b.Length<64 || b.Length>Expanded || Encoding.ASCII.GetString(b,0,8)!="GUVSCN01" || BitConverter.ToUInt32(b,8)!=b.Length ||
            BitConverter.ToUInt32(b,12)!=Checksum(b) || b[42]!=Speed(speed)|| BitConverter.ToUInt16(b,16)!=t.Width ||
            Convert.ToHexString(b,48,16)!=Token(t)||offsets.Length!=14)return false;
        for(int i=0;i<14;i++)if(-offsets[i]!=b[28+i])return false;
        return true;
    }
 }
}
