// Eclipse is an optional desktop drawing style. The EFI only receives bounded
// pixel spans in the existing format. No image, fonts or effects run in firmware.
namespace G615Studio {
 public static class EclipseIcon {
    public static DrawingImage Create(Design design){
        var art=new DrawingGroup();
        using(var pen=art.Open()){
            Color a=Artist.Parse(design.Colors["LogoA"]),b=Artist.Parse(design.Colors["LogoB"]);
            double shine=design.Glow?design.Light*.01:0;
            static SolidColorBrush Ink(Color c,double alpha=1){
                c.A=(byte)Math.Clamp(Math.Round(255*alpha),0,255);return new SolidColorBrush(c);
            }
            static Color Fade(Color c,double k){c.A=(byte)Math.Clamp(Math.Round(k*255),0,255);return c;}
            void Aura(Point at,double w,double h,Color col,double intensity){
                var g=new RadialGradientBrush();
                g.GradientStops.Add(new GradientStop(Fade(col,intensity),0));
                g.GradientStops.Add(new GradientStop(Fade(col,intensity*.33),.39));
                g.GradientStops.Add(new GradientStop(Fade(col,0),1));
                pen.DrawEllipse(g,null,at,w,h);
            }
            // A split chromosphere with the diamond ring at second contact.
            var c=new Point(30.3,33.3);var sun=new Point(46.05,16.4);
            pen.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,64,64));
            Aura(c,30,30,b,.54*shine);
            var rim=new LinearGradientBrush{StartPoint=new Point(.12,.94),EndPoint=new Point(.88,.06)};
            rim.GradientStops.Add(new GradientStop(b,0));
            rim.GradientStops.Add(new GradientStop(a,.59));
            rim.GradientStops.Add(new GradientStop(Color.FromRgb(255,250,219),1));
            pen.DrawEllipse(Ink(Color.FromRgb(6,7,11)),new Pen(Ink(b,.34),1),c,23.8,23.8);
            pen.DrawEllipse(rim,null,c,23.4,23.4);
            pen.DrawEllipse(Ink(Color.FromRgb(4,7,11)),null,new Point(28.4,35.2),19.35,19.35);
            pen.DrawGeometry(null,new Pen(Ink(b,.91),1.9),Geometry.Parse("M 8.8 24.7 A 23 23 0 0 0 36.9 55.35"));
            pen.DrawGeometry(null,new Pen(Ink(a,.88),1.5),Geometry.Parse("M 5.3 30.4 A 25.2 25.2 0 0 1 33.5 8.3"));
            pen.DrawGeometry(null,new Pen(Ink(b,.99),1.65),Geometry.Parse("M 55.8 28.2 A 25.9 25.9 0 0 1 20.4 57.2"));
            pen.DrawGeometry(null,new Pen(Ink(b,.80),1.3),Geometry.Parse("M 12 36.2 A 16.4 16.4 0 0 1 27.4 19"));
            Aura(sun,16,16,b,.98*shine);
            Aura(sun,10,10,a,shine);
            var flash=Geometry.Parse("M 46 2 C 47.4 12.8 48.9 14.4 61.4 16.4 C 49.8 18.1 48.1 19.6 46 30.6 C 44.4 19.8 42.3 18.3 31.1 16.4 C 42.2 14.9 44.6 12.8 46 2 Z");
            pen.DrawGeometry(Brushes.White,new Pen(Ink(Color.FromRgb(255,235,187)),.7),flash);
            pen.DrawEllipse(Brushes.White,null,sun,2.25,2.25);
        }
        art.Freeze();
        var result=new DrawingImage(art);result.Freeze();return result;
    }
 }
 public sealed partial class Artist {
    static double Clamp01(double x)=>Math.Clamp(x,0,1);
    static double MixD(double a,double b,double u)=>a+(b-a)*u;
    static double Smooth01(double x){x=Clamp01(x);return x*x*(3-2*x);}
    static double Easing(double lower,double upper,double x)=>Smooth01((x-lower)/(upper-lower));
    static double Noise(int x,int y){
        uint h=unchecked((uint)x*0x37476139u+(uint)y*0x66826513u+0xd86b048bu);
        h^=h>>14;h=unchecked(h*0x9e3779b9u);h^=h>>16;
        return (h&65535)/65535d;
    }
    internal static double Mist(double x,double y){
        int a=(int)Math.Floor(x),b=(int)Math.Floor(y);
        double u=Smooth01(x-a),v=Smooth01(y-b);
        return MixD(MixD(Noise(a,b),Noise(a+1,b),u),MixD(Noise(a,b+1),Noise(a+1,b+1),u),v);
    }
    static double Clouds(double x,double y){
        return .49*Mist(x,y)+.26*Mist(1.46*x-1.77*y,1.77*x+1.46*y)+.15*Mist(-4.7*x-.9*y,.9*x-4.7*y)+.10*Mist(9*x,9*y);
    }
    static byte L8(double value)=>(byte)Math.Clamp((int)(value+.5),0,255);
    static int Pixel(double red,double green,double blue,double alpha=1){
        int a=L8(255*alpha);
        return (a<<24)|(L8(Clamp01(red/255)*a)<<16)|(L8(Clamp01(green/255)*a)<<8)|L8(Clamp01(blue/255)*a);
    }
    static BitmapSource Surface(int w,int h,int[] pixels){
        var tex=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,pixels,w*4);
        tex.Freeze();return tex;
    }
    static LinearGradientBrush Band(double x1,double y1,double x2,double y2,params (double u,Color c)[] stops){
        var fill=new LinearGradientBrush{MappingMode=BrushMappingMode.Absolute,StartPoint=new Point(x1,y1),EndPoint=new Point(x2,y2)};
        foreach(var stop in stops)fill.GradientStops.Add(new GradientStop(stop.c,stop.u));
        fill.Freeze();return fill;
    }
    void Ray(double x,double y,double h,double v,string key,double opacity,double width){
        if(opacity<.002)return;
        var tint=Band(x-h,y-v,x+h,y+v,(0,C(key,0)),(.39,C(key,opacity*.43)),(.5,C(key,opacity)),(.61,C(key,opacity*.43)),(1,C(key,0)));
        Line(x-h,y-v,x+h,y+v,tint,width);
    }
    void Spark(Point p,double span,double sy,string color,double hot){
        if(hot<=.01)return;
        if(t.Glow){
            Light(p.X,p.Y,span*.78,sy*.63,color,.37*hot);
            Light(p.X,p.Y,span*.4,sy*.3,color,.71*hot);
        }
        double f=Math.Min(1,hot);
        Ray(p.X,p.Y,span,0,color,.76*f,.9);
        Ray(p.X,p.Y,0,sy,"#FFF4DC",.77*f,.9);
        double w=span*.31,h=sy*.56,b=Math.Min(2,sy*.18);
        dc.DrawGeometry(B("#FFF6E5",f),null,Poly(p.X-w,p.Y,p.X-b,p.Y-b,p.X,p.Y-h,p.X+b,p.Y-b,
            p.X+w,p.Y,p.X+b,p.Y+b,p.X,p.Y+h,p.X-b,p.Y+b));
        Circle(p.X,p.Y,Math.Max(.8,b*.78),B("#FFFFFF",f));
    }
    void OrbitGlyph(double x,double y){
        Circle(x,y,9,null,P(B("Rim",.86),1.35));
        Circle(x,y,4.5,null,P(B("LogoA"),1.25));
        dc.PushTransform(new RotateTransform(-32,x,y));
        dc.DrawEllipse(null,P(B("P"),1.25),new Point(x,y),14.6,3.8);
        Circle(x+14.4,y,1.75,B("Accent"));dc.Pop();
    }
    void LunarTag(){
        Line(0,4,0,27,B("Rule",.63),1);
        string txt=L("Tagline");
        // Gentle tracking for the preset wordmark. Preserve custom text as typed.
        if(txt=="ECLIPSE"){
            for(int i=0;i<txt.Length;i++)Type(txt[i].ToString(),24+17*i,15.5,17.7,"Accent",15,1,1,600);
        }else Type(txt,16,15.5,15.2,"Accent",158,0,1,570);
    }
    [ThreadStatic] static string skyId;
    [ThreadStatic] static BitmapSource skyMap;
    // Sky geometry does not depend on palette. Cache the four illumination
    // coefficients so a color drag only recolors, never rebuilds the field.
    struct SkyPoint{
        public float Deep,Blue,Coal;
        public SkyPoint(double k,double blue,double coal){
            Deep=(float)k;Blue=(float)blue;Coal=(float)coal;
        }
    }
    static readonly Lazy<SkyPoint[]> skyPoints=new Lazy<SkyPoint[]>(CreateSky);
    static SkyPoint[] CreateSky(){
        const int w=1280,h=800;
        var points=new SkyPoint[w*h];
        Parallel.For(0,h,new ParallelOptions{MaxDegreeOfParallelism=5},y=>{
            for(int x=0;x<w;x++){
                double u=x/1280.0,v=y/800.0;
                double dust=Clouds(x*.0055,y*.006);
                double warp=132*(dust-.49)+42*(Mist(.013*x,.014*y)-.48);
                double band=y+(.64*x)-943+warp;
                double haze=Math.Exp(-band*band/17600);
                double gas=Math.Abs(Clouds((x+warp)*.015,(y+warp)*.017)-.49);
                double fog=(.075+1.35*gas+.58*dust)*haze*(.33+.67*u);
                double gap=band+26+warp*.60;
                double coal=Math.Exp(-gap*gap/7600)*Math.Max(0,dust-.27)*.108;
                points[y*w+x]=new SkyPoint(dust,(.05+.46*dust*dust+fog)*(.24+.52*v)*.9,coal);
            }
        });
        return points;
    }
    BitmapSource DeepSky(){
        // The sky is slowly varying. Fine stars and orbital lines are drawn
        // separately at output resolution. Seeded noise keeps all frames stable.
        string id=t.Colors["Night"]+t.Colors["Deep"]+t.Colors["Iris"]+t.Colors["Horizon"]+t.Strength;
        if(skyMap!=null&&skyId==id)return skyMap;
        Color night=C("Night"),deep=C("Deep"),cold=C("Iris"),sun=C("Horizon");
        const int w=1280,h=800;
        double strength=t.Strength*.01;
        var pixels=new int[w*h];
        var points=skyPoints.Value;
        Parallel.For(0,h,new ParallelOptions{MaxDegreeOfParallelism=5},y=>{
            double v=y/800d;
            for(int x=0;x<w;x++){
                SkyPoint cell=points[y*w+x];
                double dx=x-948,dy=y-300;
                double amb=Math.Exp(-(dx*dx*.000004+dy*dy*.000009));
                double blue=cell.Blue*strength,coal=cell.Coal*strength,dust=cell.Deep;
                double edge=.15+.85*Math.Sin(Math.PI*(v*.79+.08));
                double k=.24*edge*strength+amb*.13;
                double r=night.R+deep.R*k+cold.R*blue+sun.R*coal;
                double g=night.G+deep.G*k+cold.G*blue+sun.G*coal;
                double b=night.B+deep.B*k+cold.B*blue+sun.B*coal;
                // Keep the atmospheric horizon above the progress strip
                // and beneath the instrument and CPU readouts at all x.
                double m=y-679-(x-959.0)*(x-959.0)*.000025;
                double fall=Math.Exp(-(x-956.0)*(x-956.0)*.0000026);
                if(m>-116){
                    double fade=1-.81*Easing(-1,4,m);
                    double cut=Math.Max(0,1+Math.Min(m,0)/116);
                    double lim=fall*strength*(.39+dust)*cut*(.096*Math.Exp(-Math.Abs(m)/19)+
                            .236*Math.Exp(-Math.Abs(m)/3)+.31*Math.Exp(-Math.Abs(m)/.90));
                    double sunrise=Math.Exp(-Math.Abs(m)/4.5-(x-963.0)*(x-963.0)*.000065)*strength;
                    r+=sunrise*58;g+=sunrise*29;b+=sunrise*10;
                    r=r*fade+lim*sun.R;g=g*fade+lim*sun.G;b=b*fade+lim*sun.B;
                }
                double grain=(Noise(x+173,y-21)-.5)*1.75;
                pixels[x+y*w]=Pixel(r+grain,g+grain,b+grain);
            }
        });
        skyMap=Surface(w,h,pixels);skyId=id;return skyMap;
    }
    void Starfield(bool instruments=true){
        dc.DrawImage(DeepSky(),new Rect(0,0,1280,800));
        double k=t.Strength*.01;
        if(t.Stars){
            // Warm and cool stellar populations. The top and bottom strips
            // stay quiet for the device name, live numbers and handoff text.
            string[] keys={"#E7EFFF","#AECFFF","#FFCF9A","#EAF6FF","#8BAEF4"};
            for(int j=0;j<2640;j++){
                double x=1280*Noise(j,1),y=800*Noise(j,2);
                double roll=Noise(j,4),z=roll*roll*roll*roll;
                double strength=(.24+.76*Easing(49,170,y))*(1-.94*Easing(585,710,y))*(.46+.54*Easing(520,790,x));
                if(y>704||strength<.03)continue;
                var key=keys[j%keys.Length];double a=strength*k;
                double r=.24+.62*z;
                if(roll>.993)Light(x,y,3.8,3.8,key,.28*a);
                Circle(x,y,r,B(key,a*(.18+.77*z)));
            }
            foreach(var s in new[]{(739,280,4.5),(1230,426,5.2),(827,144,3.6),(1178,190,4.1),(675,80,3.9),(302,688,3.0),(768,522,3.3),(1234,118,2.9)}){
                var p=new Point(s.Item1,s.Item2);
                Light(p.X,p.Y,s.Item3*1.6,s.Item3*1.6,"#A2CEFF",.27*k);
                Spark(p,s.Item3*1.46,s.Item3,"#8ABEFF",.77*k);
            }
        }
        if(t.Traces&&instruments){
            // Reference meridian and a low horizon, kept separate from
            // the active progress rail. 
            var ink=Band(48,0,1232,0,(0,C("Rim",.8)),(.22,C("Rule",.36)),(.52,C("Rule",.07)),(.72,C("Rule",.17)),(1,C("Rim",.56)));
            Line(48,99,1231,99,ink,.88);
            Line(48,99,135,99,B("Rim",.96),1.8);
            Box(1228,97.5,3,3,0,B("Accent",.9));
            if(t.Etching){
                for(int i=0;i<3;i++)Slant(143+i*6,96,2.4,6,3,B("Rim",.89-.23*i));
                for(int j=0;j<22;j++){
                    double x=487+j*14.3;
                    Line(x,99,x,99-(j%7==0?5:2),B("Rule",.46*t.Lines*.01),1);
                }
            }
        }
    }
    void LunarPanel(double w,double h){
        double bevel=t.Bevel,shine=t.Channel*.01,l=t.Luster*.01;
        var outline=Poly(0,0,w-bevel,0,w,bevel,w,h,bevel,h,0,h-bevel);
        var bg=Band(0,0,w,h,(0,C("Surface",.87*t.Tint*.01)),(.70,C("Night",.90*t.Tint*.01)),(1,C("Deep",.64*t.Tint*.01)));
        var border=Band(0,0,w,h,(0,C("Rim",.77*shine)),(.20,C("Rule",.31*shine)),(.70,C("Rule",.14*shine)),(1,C("Rim",.61*shine)));
        dc.DrawGeometry(bg,P(border,1.1),outline);
        dc.PushClip(outline);
        if(t.Glow){
            Light(32,-55,310,173,"OuterGlow",.092*l);
            Light(w,490,135,370,"Iris",.115*l);
        }
        Box(0,0,w,67,0,B("Surface",.14));
        dc.Pop();
        if(t.Etching){
            Line(0,0,49,0,B("Rim",.92*shine),2);
            Line(0,0,0,23,B("Rim",.9*shine),1.9);
            Line(w,h-28,w,h,B("Rim",.77*shine),1.8);
            Line(w-45,h,w,h,B("Rim",.82*shine),1.9);
            if(bevel>0){
                Line(w-bevel,0,w,bevel,B("Rim",.82*shine),1.4);
                Line(0,h-bevel,bevel,h,B("Rule",shine*.75),1.4);
            }
            for(int j=0;j<3;j++)Box(w-109+j*6,h-1.25,3.5,2.5,0,B("Rule",(.3+j*.21)*shine));
        }
    }
    void LunarFocus(double y,double h,string mark){
        double a=y-h*.48,b=y+h*.48;
        var shade=Band(15,y,704,y,(0,C(mark,.175)),(.24,C(mark,0)),(.71,C(mark,0)),(1,C(mark,.079)));
        dc.DrawGeometry(shade,P(B(mark,.27),.8),Poly(16,a,699,a,706,a+7,706,b,23,b,16,b-7));
        Line(16,a+2,16,b-7,B(mark,.95),2.8);
        Line(684,b,705,b,B(mark,.82),1.2);
        if(t.Glow)Light(23,y,13,h*.70,mark,.19);
    }
    void PhaseIcon(double x,double y,bool accepted,bool verified,string key){
        if(verified){
            Line(x-5,y,x-1.6,y+3.4,B(key),1.9);
            Line(x-1.6,y+3.4,x+5.3,y-4.2,B(key),1.9);
        }else if(accepted){
            var phase=new CombinedGeometry(GeometryCombineMode.Exclude,
               new EllipseGeometry(new Point(x,y),5.1,5.1),new EllipseGeometry(new Point(x-2.8,y-1.1),4.2,4.2));
            phase.Freeze();dc.DrawGeometry(B(key),null,phase);
        }else Circle(x,y,4.7,null,P(B(key,.86),1.1));
    }
    void Transit(double f){
        double x=f*1172,h=t.ProgressHeight;
        Box(0,6-h*.5,1172,h,h*.3,B("Track",.80));
        if(f>0){
            var fill=Band(0,0,1172,0,(0,C("BarA")),(.66,C("BarB")),(1,C("LogoA")));
            dc.PushClip(new RectangleGeometry(new Rect(0,-6,x,24)));
            Box(0,6-h*.5,1172,h,h*.25,fill);
            Line(0,6,1172,6,B("#FFF9DE",.37),Math.Min(1.1,h/3));
            dc.Pop();
        }
        if(t.Ticks){
            for(int j=0;j<=28;j++){
                double a=1172*j/28.0;
                bool tall=j%7==0;
                Line(a,6+h*.5+3,a,6+h*.5+(tall?9:5),B(j<=f*28?"BarB":"Rule",tall?.82:.48),tall?1.35:.95);
            }
        }
        if(t.Indicator){
            if(t.Glow)Light(x,6,22,9,"BarB",.64*t.Light*.01);
            Circle(x,6,4.2,B("Night"),P(B("BarB"),1.8));
            Arc(x,6,4.55,-115,100,B("#FFEDD2"),1.28);
        }
    }
    const double SolarRadius=138.5,MidTrack=146.6;
    [ThreadStatic] static string coronaId;
    [ThreadStatic] static BitmapSource coronaMap,litCorona;
    BitmapSource rimLight;
    // Compute the dim and bright radiance maps once. During the sweep the
    // moving shadow and the angular reveal are the only changes to the sun.
    BitmapSource SolarMap(){
        int n=(int)Math.Clamp(Math.Ceiling(520*scale*t.Parts["Gauge"].Size*.01/8)*8,512,1440);
        string id=n+"|"+t.Colors["OuterGlow"]+t.Colors["ProgressA"]+t.Colors["ProgressB"]+t.Colors["LogoA"]+
             t.Luster+"|"+t.Light+"|"+t.Glow+"|"+t.Echo;
        if(coronaMap!=null && litCorona!=null && coronaId==id){rimLight=litCorona;return coronaMap;}
        var pixels=new int[n*n];var lightPixels=new int[n*n];
        double unit=520.0/n,shine=t.Glow?t.Light*.01:0;
        Color fire=C("OuterGlow"),plasma=C("ProgressA"),amber=C("ProgressB"),white=C("LogoA");
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=5},row=>{
            double y=(row+.5)*unit-260;
            for(int i=0;i<n;i++){
                double x=(i+.5)*unit-260;
                double r=Math.Sqrt(x*x+y*y),d=r-SolarRadius;
                if(r>=259.5 || r<.01)continue;
                double u=x/r,v=y/r;
                double edge=1.3*(Mist(41*u,41*v)-.5)+.92*(Mist(125*u,125*v)-.5)+.61*(Mist(280*u,280*v)-.5);
                d+=edge;
                if(d<=0){
                    // Two scales of granules, irregular bright ridges and
                    // small dark knots along the exposed crescent.
                    double swirl=Clouds(x*.046-3,y*.046+13);
                    double m=Clouds(x*.226+2.5*swirl,y*.226+1.8*swirl);
                    double speck=Mist(1.24*x-.5,.99*y+.1);
                    double lane=1-Clamp01(6.4*Math.Abs(m-.54));
                    double z=Clamp01(.27+1.07*(swirl-.405)+.94*(m-.5)+.47*(speck-.49)+lane*.19);
                    double fleck=Easing(.65,.96,z);
                    double rim=Math.Exp(d/1.9)*.88;
                    double a=.71+.29*Smooth01(z+.19);
                    double warm=Clamp01(z*.95+rim);
                    double core=.45*fleck+.33*lane*speck+rim;
                    pixels[row*n+i]=Pixel(MixD(plasma.R,white.R,warm)*a+64*core,
                                      MixD(plasma.G*.56,white.G,warm)+76*core,
                                      MixD(plasma.B,white.B*.91,warm)+99*core,1);
                }else{
                    if(shine<=0)continue;
                    double curl=(Mist(u*5+7,v*5+4)-.5)*d*.010;
                    double band=Clouds(1.9*u+11,1.9*v-2);
                    double turbulence=Clouds(x*.094,y*.094);
                    curl+=.048*(turbulence-.48)*Math.Min(d*.10,1);
                    double s=u-v*curl,radialY=v+u*curl;
                    double fine=Mist(s*195+3,radialY*195+7);
                    double mid=.46*Mist(s*14+5,radialY*14+30)+.29*Mist(s*37-2,radialY*37+9)+.25*Mist(s*96,radialY*96);
                    double plume=Clamp01((mid-.29)*2.54);
                    double broad=.52*band+.48*Mist(6.5*s-1.9,6.5*radialY+1.4);
                    double length=18+36*broad+30*Math.Pow(Math.Abs(u),3);
                    double thin=Clamp01((fine-.48)*2.5);
                    double near=Math.Exp(-d/(1.4+4.7*plume));
                    double tail=Math.Exp(-d/(length*(.38+.59*plume)));
                    double soft=(.20+.45*broad)*Math.Exp(-d/(length*.70));
                    double ray=tail*(.11+.71*Math.Pow(plume,2.5)+.37*thin*plume)*(.56+.81*turbulence);
                    double flare=Math.Exp(-d/10)*Math.Pow(Math.Max(0,(turbulence-.32)*1.62),2.4);
                    double knot=Math.Exp(-d/1.05);
                    double luminous=1.20*near+1.43*ray+soft+1.64*flare+1.38*knot;
                    luminous*=1-.40*Easing(1,6,d)*(1-Easing(12,17,d));
                    luminous*=shine*(1-Easing(69,121,d))*(1-Easing(151,201,Math.Abs(y)))*(1-Easing(205,224,-x));
                    double alpha=Clamp01(luminous*.92);
                    // Only the inner streamers respond to the travelling front.
                    double reveal=t.Echo?.59*(1-Easing(24,60,d))*Easing(6,16,d):0;
                    double prior=alpha*(1-reveal);
                    double red=MixD(fire.R,amber.R,near)+53*near+60*knot;
                    double green=MixD(fire.G*.59,amber.G,near)+38*near+74*knot+65*flare;
                    double blue=MixD(fire.B*.94,amber.B,near)+25*near+125*knot+22*flare;
                    pixels[row*n+i]=Pixel(red,green,blue,prior);
                    if(reveal>0 && alpha>0){
                        double amount=Clamp01((alpha-prior)/(1-prior));
                        lightPixels[row*n+i]=Pixel(red+22,green+11+22*near,blue+2,amount);
                    }
                }
            }
        });
        litCorona=Surface(n,n,lightPixels);rimLight=litCorona;
        coronaMap=Surface(n,n,pixels);coronaId=id;
        return coronaMap;
    }
    void Prominences(){
        if(!t.Glow||!t.Traces)return;
        double k=t.Light*.01;
        // Bundles of curved filaments reconnect at the photosphere.
        foreach(var item in new[]{(18d,18d,29d),(40d,9d,17d),(71d,17d,26d),(137d,24d,40d),
                (169d,12d,23d),(195d,15d,35d),(238d,19d,27d),(285d,8d,19d),(314d,22d,39d),(343d,14d,26d)}){
            double baseA=item.Item1;
            for(int j=0;j<17;j++){
                double lean=Noise(j,(int)baseA),lift=Noise((int)baseA+91,j);
                double extent=item.Item2*(.38+.71*lift);
                double height=item.Item3*(.52+.59*lean);
                double a=baseA-extent*.5+2.4*(lean-.5);
                var path=new StreamGeometry();
                using(var c=path.Open()){
                    c.BeginFigure(At(cx,cy,SolarRadius+.7,a),false,false);
                    c.BezierTo(At(cx,cy,SolarRadius+height*1.02,a-3.4),At(cx,cy,SolarRadius+height*(1.16+.30*lift),a+extent*1.16),
                        At(cx,cy,SolarRadius+.6,a+extent),true,false);
                }
                path.Freeze();
                dc.DrawGeometry(null,P(B(j%4==0?"ProgressB":"OuterGlow",k*(.12+.34*lean)),.37+.39*lift),path); 
            }
        }
        for(int j=0;j<740;j++){
            double angle=Noise(11,j)*360,r=139.2+Math.Pow(Noise(18,j),3)*64;
            var p=At(cx,cy,r,angle);
            double depth=Noise(8,j),hot=(.19+Math.Pow(depth,5)*.76)*k;
            if(depth>.972)Light(p.X,p.Y,2.3,2.3,"OuterGlow",.63*k);
            Circle(p.X,p.Y,.18+depth*.48,B(depth>.82?"LogoA":"ProgressA",hot));
        }
    }
    void EclipseStatic(bool instruments=true){
        dc.DrawImage(SolarMap(),new Rect(cx-260,cy-260,520,520));
        Prominences();
        double g=t.Channel*.01;
        // A twin unlit track stays readable against both sky and corona.
        Circle(cx,cy,MidTrack,null,P(B("Night",.66),14.0));
        foreach(double r in new[]{MidTrack-4.1,MidTrack+4.1}){
            Circle(cx,cy,r,null,P(B("Track",.80),Math.Max(1.1,Math.Min(5.2,t.Thickness*.55))));
            Circle(cx,cy,r,null,P(B("ProgressA",.24),.86));
        }
        if(t.Ticks && instruments){
            for(int j=0;j<t.SmallTicks;j++){
                double a=Start+360.0*j/t.SmallTicks;
                bool major=(j%Math.Max(1,t.SmallTicks/12))==0;
                var start=At(cx,cy,major?174:177.6,a);
                var end=At(cx,cy,181,a);
                dc.DrawLine(P(B(major?"LogoA":"Rule",major?.88:.73),major?1.27:.91),start,end);
            }
        }
        if(t.Etching && instruments){
            for(int i=0;i<4;i++){
                double a=90*i;
                Arc(cx,cy,184,a+4,82,B("Rim",.28*g),.9);
                Arc(cx,cy,188,a+34,22,B("Rule",.70*g),1);
                dc.DrawLine(P(B("LogoA",.92*g),1.34),At(cx,cy,174,a),At(cx,cy,189,a));
                var p=At(cx,cy,184,a);
                Circle(p.X,p.Y,2.55,B("Night"),P(B("LogoA",g),1));
            }
            foreach(double sign in new[]{-1.0,1.0}){
                Line(cx+sign*194,cy,cx+sign*215,cy,B("Rim",.59*g),.8);
                Box(cx+sign*206-1.6,cy-1.6,3.2,3.2,0,B("LogoA",g));
            }
        }
        if(t.Metrics&&instruments){
            if(t.GuideLines){
                Line(19,458,414,458,B("Rule",.28));
                Line(149,476,149,518,B("Rule",.24));Line(284,476,284,518,B("Rule",.24));
            }
            for(int k=0;k<3;k++)
                Type(L(k==0?"CountA":k==1?"CountB":"CountC"),81.5+135*k,511,14,"Muted",122,1,0,520);
        }
    }
    DrawingGroup moonSurface,eclipseBand;
    EllipseGeometry photosphereClip;
    void Umbra(){
        Circle(cx,cy,141.5,B("#030509"));
        if(t.Glow){
            var edge=new RadialGradientBrush{Center=new Point(.47,.47),GradientOrigin=new Point(.47,.47),RadiusX=.55,RadiusY=.55};
            edge.GradientStops.Add(new GradientStop(C("Deep",.32),0));
            edge.GradientStops.Add(new GradientStop(C("Deep",.03),.74));
            edge.GradientStops.Add(new GradientStop(C("Iris",.22),1));
            edge.Freeze();Circle(cx,cy,141.5,edge);
            Light(cx+35,cy+140,162,68,"Iris",.18*t.Light*.01);
        }
    }
    // Cubic timing keys are specified in motion beats. The arrival speed
    // of one interval is the departure speed of the next, with no reset.
    internal static double Join(double x,double start,double end,double a,double b,double va,double vb){
        double u=Clamp01((x-start)/(end-start)),v=1-u;
        return (1+2*u)*v*v*a+u*u*(3-2*u)*b+(end-start)*u*v*(v*va-u*vb);
    }
    static double Fall(double x,double mean,double spread){
        double t=(x-mean)/spread;return Math.Exp(-t*t);
    }
    void SolarTransit(double f){
        moonSurface??=FixedDrawing(Umbra);
        if(photosphereClip==null){
            photosphereClip=new EllipseGeometry(new Point(cx,cy),SolarRadius+1.14,SolarRadius+1.14);
            photosphereClip.Freeze();
        }
        // Drift under a broad exposed limb, swing through the brightest part,
        // then curve toward the last few beads of sunlight above the disk.
        double shift=f<.172?Join(f,0,.172,68,59,-12,-102):
                     f<.444?Join(f,.172,.444,59,33,-102,-54):
                     f<.64?Join(f,.444,.64,33,24,-54,-70):
                     f<.864?Join(f,.64,.864,24,7.8,-70,-43):
                     Join(f,.864,1,7.8,0,-43,-9);
        double lift=f<.225?Join(f,0,.225,89,108,28,116):
                    f<.55?Join(f,.225,.55,108,133,116,31):
                    Join(f,.55,1,133,139.64,31,0);
        double tilt=f<.187?Join(f,0,.187,69,76,20,0):
                    f<.64?Join(f,.187,.64,76,34,0,-93):
                    f<.827?Join(f,.64,.827,34,8,-93,-120):
                    Join(f,.827,1,8,0,-120,0);
        tilt=Start+Direction*tilt;
        var p=At(cx,cy,-shift,tilt);
        dc.PushClip(photosphereClip);
        if(shift>0){
            var shadow=new EllipseGeometry(p,lift,lift);
            shadow.Freeze();dc.PushClip(shadow);
        }
        dc.DrawDrawing(moonSurface);
        if(shift>0)dc.Pop();
        if(shift>.04){
            double rad=SolarRadius+1.14;
            double ratio=Math.Clamp((lift*lift+shift*shift-rad*rad)/(2*lift*shift),-1,1);
            double half=180/Math.PI*Math.Acos(ratio);
            double visibility=Easing(.12,1.65,shift);
            Arc(p.X,p.Y,lift-.4,tilt-half,half*2,B("LogoA",.79*visibility),.78);
            // Compact, bright horns at the two intersections. The high point
            // skims the solar edge as the lunar orbit changes course.
            if(t.Glow){
                double peak=(.54+.46*Fall(f,.64,.24))*visibility*t.Light*.01;
                var tip=At(p.X,p.Y,lift,tilt-Direction*half);
                Light(tip.X,tip.Y,11.7,10.4,"Accent",peak);
                Circle(tip.X,tip.Y,1.65,B("#FFF8D1",peak));
            }
        }
        dc.Pop();
    }
    void LunarPhases(double f){
        if(!t.Etching)return;
        // The sequence wakes up one crescent at a time. A highlight runs down
        // both sides of the arc and meets the hollow central eclipse mark.
        double launch=Easing(.17,.41,f);
        if(launch<.00001)return;
        for(int i=-3;i<=3;i++){
            double x=cx+i*16.65,y=cy-69;
            double rad=i==0?6.85:Math.Abs(i)==3?3.6:4.68;
            double entry=Easing(.197+(i+3)*.041,.286+(i+3)*.041,f);
            if(entry<.005)continue;
            double wave=Fall(f,.57+.104*(3-Math.Abs(i)),.057);
            double brightness=.45*wave+.18+.45*entry;
            if(t.Glow && wave>.015)Light(x,y,8.5,7.7,"LogoA",.7*wave);
            if(i==0){
                if(t.Glow)Light(x,y,14,14,"OuterGlow",(.31+.35*wave)*entry*t.Light*.01);
                Circle(x,y,rad,null,P(B("ProgressB",entry),1.25));
                Circle(x+4.9,y-4.9,1.25,B("Number",entry));
            }else{
                var phase=new CombinedGeometry(GeometryCombineMode.Exclude,
                    new EllipseGeometry(new Point(x,y),rad,rad),
                    new EllipseGeometry(new Point(x+Math.Sign(i)*rad*(.44+(Math.Abs(i)-1)*.63),y),rad,rad));
                phase.Freeze();dc.DrawGeometry(B("LogoA",entry*brightness),null,phase);
            }
        }
        Line(cx-65,cy-69,cx-57,cy-69,B("Rule",.64*launch),.9);
        Line(cx+57,cy-69,cx+65,cy-69,B("Rule",.64*Easing(.42,.53,f)),.9);
    }
    void Whiplash(double f,double angle,double flash){
        if(!t.Echo||!t.Indicator||!t.Glow||t.Trail==0)return;
        double gain=t.Light*t.TipLight*.0001;
        // Hot particles peel off the primary ring along curved tangents.
        // Each birth time is tied to a location on the clock, not to fps.
        for(int i=0;i<57;i++){
            double birth=(i+.28*Noise(i,100))/59.0;
            double age=(f-birth)/(.060+.055*Noise(i,101));
            if(age<=0||age>=1)continue;
            double bend=Noise(i,102),energy=.4+.60*Noise(i,107);
            double arc=Start+360*birth*Direction;
            double boost=(.5+.5*energy)*Math.Sin(Math.PI*age);
            double radius=151.0+(14+22*energy)*age+(i%3==0?7:2)*boost;
            double pos=arc+(3+9*bend)*Direction*(1-(1-age)*(1-age));
            var a=At(cx,cy,radius,pos);
            var b=At(cx,cy,radius-1-4*boost,pos-Direction*(1.2+1.4*energy)*boost);
            double opacity=(1-age)*gain*energy;
            if((i&1)==0)Light(a.X,a.Y,3.1,3.1,"OuterGlow",opacity*.93);
            Line(a.X,a.Y,b.X,b.Y,B(i%3==0?"Number":"LogoA",Math.Min(1,opacity*1.30)),.83+.73*energy);
        }
        // Three short, differently timed lashes throw a tongue of plasma
        // above the ring. Its arc collapses back onto the leading edge.
        double begin=f<.332?.086:f<.685?.417:.700;
        double u=(f-begin)/.22;
        if(u>0 && u<1){
            double curl=Math.Sin(Math.PI*u),lobe=curl*curl*(f<.33?21:f<.68?32:23);
            double head=Start+Direction*360*(begin+.022+.13*u);
            var a=At(cx,cy,151,head-Direction*(8+9*curl));
            var b=At(cx,cy,154+lobe,head-Direction*7);
            var d=At(cx,cy,154+lobe*1.35,head+Direction*(6+11*u));
            var e=At(cx,cy,151,head+Direction*(14+3*curl));
            var filament=new StreamGeometry();
            using(var pen=filament.Open()){
                pen.BeginFigure(a,false,false);pen.BezierTo(b,d,e,true,false);
            }
            filament.Freeze();
            dc.DrawGeometry(null,P(B("OuterGlow",curl*.53*gain),3.4),filament);
            dc.DrawGeometry(null,P(B("LogoA",curl*gain),1.14),filament);
        }
        // A pair of trailing light filaments separate briefly from the
        // diamond, turn along biased ellipses and rejoin it near totality.
        if(f>.05 && f<.979){
            double open=Easing(.05,.28,f)*(1-Easing(.77,.979,f));
            for(int i=0;i<2;i++){
                double lift=(i==0?21:12)*Math.Sin((f*(i==0?3.4:4.1)+i*.34)*Math.PI);
                double a=angle-Direction*(i==0?23:13)*open;
                double orbit=151.5+open*(5+Math.Abs(lift));
                var star=At(cx,cy,orbit,a);
                double k=gain*open*(.62+.34*flash);
                var path=new StreamGeometry();
                using(var c=path.Open()){
                    var root=At(cx,cy,151,angle-Direction*open*(i==0?44:23));
                    c.BeginFigure(root,false,false);
                    c.QuadraticBezierTo(At(cx,cy,orbit+2.2,a-Direction*open*(i==0?10:5)),star,true,false);
                }
                path.Freeze();
                dc.DrawGeometry(null,P(B("OuterGlow",k*.65),2.7),path);
                dc.DrawGeometry(null,P(B("LogoA",k),1.08),path);
                Light(star.X,star.Y,5.2,5.2,"LogoA",k);
                Circle(star.X,star.Y,1.50,B("#FFECC7",k));
            }
        }
        if(flash>.02){
            var p=At(cx,cy,MidTrack,angle);
            Spark(p,12+25*flash,9+12*flash,"LogoA",gain*flash);
        }
    }
    void LitSolarTrack(){
        if(t.Echo && t.Glow && rimLight!=null)
            dc.DrawImage(rimLight,new Rect(cx-260,cy-260,520,520));
        double width=Math.Clamp(t.Thickness*.55,1.12,5.48);
        double light=t.Light*.01;
        var inn=Band(cx-121,cy+92,cx+67,cy-138,(0,C("ProgressA")),(.62,C("ProgressB")),(1,C("Accent")));
        var outt=Band(cx-120,cy+108,cx+117,cy-85,(0,C("ProgressB")),(.53,C("ProgressA")),(1,C("ProgressB")));
        if(t.Glow)Bloom(MidTrack,"OuterGlow",.62);
        Circle(cx,cy,MidTrack,null,P(B("#160802",.9),8.2-width));
        foreach(double sign in new[]{-1d,1d}){
            double r=MidTrack+4.1*sign;
            if(t.Glow){
                Circle(cx,cy,r,null,P(B("OuterGlow",.20*light),width+4.8));
                Circle(cx,cy,r,null,P(B("OuterGlow",.47*light),width+1.55));
            }
            Circle(cx,cy,r,null,P(sign<0?inn:outt,width));
            Circle(cx,cy,r,null,P(B("#FFF8D9",.49+.0046*t.Luster),Math.Max(.85,width*.34)));
        }
    }
    void DiamondRing(double f,double k){
        double angle=Start+360*f*Direction;
        double length=Math.Min(f*360,t.Trail);
        double accent=.84*Fall(f,.236,.024)+Fall(f,.515,.031)+.79*Fall(f,.763,.018)+.85*Fall(f,.937,.042);
        double hop=1.2*Math.Sin(f*Math.PI*6)*Math.Sin(f*Math.PI);
        var p=At(cx,cy,MidTrack+hop,angle);
        double fade=(1-Smooth01(k*1.68))*t.TipLight*.01;
        if(f<1)Whiplash(f,angle,accent);
        if(length>.01&&fade>.01){
            Streak(MidTrack+4.1,angle,Direction,length,t.BeamColor,.75*fade,4);
            Streak(MidTrack-4.1,angle,Direction,length*.65,"#FFF7CD",.95*fade,2.6);
            if(t.Echo)Streak(MidTrack+11,angle,Direction,length*.60,"LogoA",.92*fade,1.08);
        }
        if(!t.Indicator)return;
        // A tight moving point expands into a single short diamond-ring
        // glint on contact. Its radiance follows the user's chosen palette.
        double impact=Smooth01(k/.205)*(1-Smooth01((k-.205)/.66));
        double power=t.TipLight*.01,hot=power*(1-.37*Smooth01(k*1.9));
        if(t.Glow){
            Light(p.X,p.Y,16+10*accent+28*impact,16+10*accent+20*impact,t.BeamColor,hot*.82);
            Light(p.X,p.Y,11+10*impact,11+10*impact,"LogoA",hot);
            Light(p.X,p.Y,6+6*impact,6+6*impact,"#FFFFFF",hot*.96);
        }
        if(impact>0&&t.Glow){
            Ray(p.X,p.Y,125*impact,0,"ProgressB",.85*impact,1.5);
            Ray(p.X,p.Y,85*impact,0,"#FFF7ED",.92*impact,.83);
            Ray(p.X,p.Y,0,23*impact,"LogoA",.68*impact,1.16);
            for(int j=-3;j<=3;j++){
                if(j==0)continue;
                double v=angle+j*3.0;
                var q=At(cx,cy,142.5,v);
                double amount=impact*(1.01-.18*Math.Abs(j));
                Light(q.X,q.Y,7,7,"ProgressB",amount);
                Circle(q.X,q.Y,2.7*amount,B("#FFFAD7",amount));
            }
        }
        if(t.Tip=="Blade"){
            dc.DrawLine(P(B("Accent",hot),5),At(cx,cy,138,angle),At(cx,cy,156,angle));
            dc.DrawLine(P(B("#FFFFFF"),1.9),At(cx,cy,137,angle),At(cx,cy,157,angle));
        }else if(t.Tip=="Spark"){
            Circle(p.X,p.Y,3.75,B("#FFE9BC"));Spark(p,28+impact*29,14+impact*10,t.BeamColor,hot);
        }else{
            double w=4.6+impact*2.0+accent*1.7,h=7+impact*2.1+accent*1.15;
            double bank=12*Math.Sin(8*Math.PI*f)*Math.Sin(Math.PI*f);
            dc.PushTransform(new RotateTransform(angle+90+bank,p.X,p.Y));
            dc.DrawGeometry(B("#FFFCE9"),P(B("LogoA",.88),1.35),Poly(p.X-w,p.Y,p.X,p.Y-h,p.X+w,p.Y,p.X,p.Y+h));
            dc.Pop();
            Ray(p.X,p.Y,16+impact*21,0,"#FFF6D4",.82*hot,1.0);
        }
        if(impact>.005)Spark(p,35+impact*32,21+impact*8,"LogoA",impact);
        if(k>.14&&t.Tip=="Diamond"){
            double lockOn=Easing(.14,.51,k);
            double w=15*lockOn,h=12.5*lockOn;
            if(t.Glow)Light(p.X,p.Y,22,16,"LogoA",.53*lockOn);
            var flash=new StreamGeometry();
            using(var c=flash.Open()){
                c.BeginFigure(new Point(p.X,p.Y-h),true,true);
                for(int i=0;i<4;i++){
                    double a=-90+90*i;
                    c.QuadraticBezierTo(At(p.X,p.Y,1.85*lockOn,a+45),At(p.X,p.Y,i%2==0?w:h,a+90),true,true);
                }
            }
            flash.Freeze();
            dc.DrawGeometry(B("#FFF9E8",lockOn),null,flash);
            Ray(p.X,p.Y,37*lockOn,0,"LogoA",.68*lockOn,.84);
        }
    }
    void EclipseDynamic(double f,int phase,double finish,string state,string desc,string ink,bool instruments=true){
        double k=t.FinishPulse&&f>=1?Clamp01(finish):0;
        SolarTransit(f);
        if(f>.0000001){
            eclipseBand??=FixedDrawing(LitSolarTrack);
            if(f<1)dc.PushClip(Wedge(Start,360*f,Direction));
            dc.DrawDrawing(eclipseBand);
            if(t.Ticks && instruments){
                var high=P(B("Accent",.98),1.4);var low=P(B("LogoA",.89),1.02);
                for(int j=0;j<t.SmallTicks;j++){
                    double a=Start+j*360.0/t.SmallTicks;
                    bool major=j%Math.Max(1,t.SmallTicks/12)==0;
                    dc.DrawLine(major?high:low,At(cx,cy,major?174:177.6,a),At(cx,cy,181,a));
                }
            }
            if(f<1)dc.Pop();
        }
        DiamondRing(f,k);
        if(!instruments)return;
        LunarPhases(f);
        double level=18;
        if(t.Etching){
            foreach(double dir in new[]{-1d,1d}){
                Line(cx+dir*69,level,cx+dir*119,level,B("Rule",.59),.9);
                double x=cx+dir*69;
                dc.DrawGeometry(B(ink),null,Poly(x-2.6,level,x,level-2.6,x+2.6,level,x,level+2.6));
            }
        }
        Type(L(state).ToUpperInvariant(),cx,level,15,ink,123,1,2,600);
        int n=(int)Math.Floor(100*f+.00001);
        if(k>0){
            double pulse=Settle(k);
            dc.PushTransform(new ScaleTransform(pulse,pulse,cx,cy-6));
        }
        // Keep the figures inside the shadow until there is space for
        // them to ease into the fixed optical center.
        double open=Easing(.083,.448,f);
        double readoutX=cx-57*(1-open),readoutY=cy+21*(1-open);
        if(t.Percent){
            double group=n<10?46:n<100?87:126;
            Type(n.ToString(Invariant),readoutX-14,readoutY-8,78,"Number",group,1,3,620);
            Type("%",readoutX+group*.5+3,readoutY-19,30,"Accent",31,1,3,560);
        }else Type(FormatCount(phase,28),readoutX,readoutY,38,"Number",181,1,3,620);
        if(k>0)dc.Pop();
        if(t.Percent&&k<.18)Type(phase.ToString("00",Invariant)+"  /  28",readoutX,readoutY+49,16.3,"Muted",137,1,2,500,1-Smooth01(k/.18));
        if(k>0)Latch(k);
        Type(L(desc),cx,434,17.4,phase==28?"Passed":"Ink",348,1,1,570);
        if(t.Metrics){
            int done=Math.Min(phase,14),checkedCount=Math.Max(0,phase-14);
            int cpus=Math.Min(checkedCount,8)*2+Math.Clamp(checkedCount-8,0,4)*4;
            Type(FormatCount(done,14),81.5,485,19.7,"Accepted",118,1,2,650);
            Type(FormatCount(checkedCount,14),216.5,485,19.7,"Passed",118,1,2,650);
            Type(FormatCount(cpus,32),351.5,485,19.7,"Ink",118,1,2,650);
        }
    }
 }
}
