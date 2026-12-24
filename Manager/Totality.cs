// Eclipse's handoff is a set of bounded positions and radial color ramps.
// The same curves drive the WPF preview and the firmware's display-only path.
namespace G615Studio {
 public static class Totality {
    public const double Contact=.225;
    public const double Quiet=.623;
    public const int RampSize=128;
    public static bool Enabled(Design d)=>d.Meter=="Eclipse" && d.FinishPulse &&
        d.Parts["Gauge"].Visible && d.Parts["Gauge"].Opacity>0;
    // Extended+ and Extended++ use the time for motion, keeping the final
    // black handoff to at most 70 ms. Legacy four-second timing is identical.
    public static int Duration(int delay)=>Math.Max(0,delay-Math.Clamp(delay/16,0,70));
    public static int Lead(int delay)=>(int)Math.Round(Duration(delay)*Contact);
    public static int Positions(int delay){
        int ms=Duration(delay)-Lead(delay);
        if(ms<32)return Math.Clamp(ms/8,1,4);
        return Math.Clamp(4*(int)Math.Round(ms*.030),4,120);
    }
    static double Curve(double a,double b,double x){double k=Math.Clamp((x-a)/(b-a),0,1);return k*k*(3-2*k);}
    static double Bell(double x,double center,double w){double t=(x-center)/w;return Math.Exp(-t*t);}
    static double Lerp(double a,double b,double k)=>a+(b-a)*k;
    // A single 8-bit emission map is shared by every pose. The compressed
    // design stores it once. Color is applied through the user's palette.
    public const int FieldSize=768;
    static readonly Lazy<byte[]> field=new Lazy<byte[]>(BuildField);
    [ThreadStatic] static string lastTexture;
    [ThreadStatic] static BitmapSource texture;
    static byte[] BuildField(){
        int n=FieldSize;
        byte[] data=new byte[n*n];
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=4},y=>{
            for(int x=0;x<n;x++){
                double u=(2*x+1.0)/n-1,v=(2*y+1.0)/n-1;
                double r=Math.Sqrt(u*u+v*v);
                if(r<.813||r>.999)continue;
                double depth=(r-.813)/.186;
                double x1=u/r,y1=v/r;
                // Fine radial jets, sweeping fans, pockets and thrown sparks
                // share a single emission map. No random numbers per frame.
                double drift=Artist.Mist(6*x1+4,6*y1-7)-.5;
                double arc=drift*depth*.185+.024*depth*(Artist.Mist(33*u,33*v)-.5);
                double p=x1-arc*y1,q=y1+arc*x1;
                double plume=.40*Artist.Mist(14*p,14*q)+.37*Artist.Mist(47*p,47*q)+.23*Artist.Mist(p*125,q*125);
                double knot=Artist.Mist(166*p+7,166*q-1);
                double grain=Artist.Mist(x*.72,y*.72);
                double length=.25+.75*Curve(.29,.82,plume);
                double baseGlow=Curve(.21,.71,plume)*(.19+.81*knot);
                double filament=Curve(.49,.78,plume)*(.59+.41*knot);
                double aura=(.37+.63*Artist.Mist(80*u,80*v))*Curve(.0,.27,depth)*(1-Curve(.21,length+.11,depth));
                double scatter=Curve(.78,.94,grain)*Curve(.27,.68,depth)*(1-Curve(.82,1,depth));
                double brightness=(.85*baseGlow+1.21*filament)*aura+.85*scatter;
                // Knotted prominences curve away from each of three active regions.
                double theta=Math.Atan2(v,u);
                for(int j=0;j<4;j++){
                    double seed=j*1.65-.53,da=theta-seed;
                    double along=Math.Cos(da),across=Math.Sin(da);
                    if(along<.965)continue;
                    double bend=(j%2==0?1:-1)*.028;
                    double off=across+depth*bend;
                    double cusp=.61+.13*(j%3)-22*off*off;
                    double n=.022*Artist.Mist(250*r,70*theta);
                    double flare=Bell(depth,cusp+n,.020)*(1-Curve(.1,.22,Math.Abs(off)));
                    brightness+=flare*.70*Curve(.025,.35,depth);
                }
                data[y*n+x]=(byte)Math.Clamp(Math.Round(brightness*255),0,255);
            }
        });
        return data;
    }
    static byte[] Palette(Design d){
        var fire=Artist.Parse(d.Colors["OuterGlow"]);var yellow=Artist.Parse(d.Colors["ProgressB"]);
        var values=new byte[1024];
        for(int j=0;j<256;j++){
            double k=j/255.0,h=Curve(.33,.94,k);
            byte Channel(double a,double b)=>(byte)Math.Clamp(Math.Round(Lerp(a,b,h)+Curve(.74,1,k)*106),0,255);
            values[j*4]=Channel(fire.B*.61,yellow.B);
            values[j*4+1]=Channel(fire.G*.63,yellow.G);
            values[j*4+2]=Channel(fire.R,yellow.R);
            values[j*4+3]=(byte)j;
        }
        return values;
    }
    public static BitmapSource Plasma(Design d){
        string id=d.Colors["OuterGlow"]+d.Colors["ProgressB"];
        if(texture!=null && id==lastTexture)return texture;
        byte[] mask=field.Value,palette=Palette(d);
        int[] output=new int[mask.Length];
        for(int i=0;i<mask.Length;i++){
            int n=mask[i];if(n==0)continue;
            int index=n*4;
            output[i]=(n<<24)|((palette[index+2]*n/255)<<16)|((palette[index+1]*n/255)<<8)|(palette[index]*n/255);
        }
        var paint=BitmapSource.Create(FieldSize,FieldSize,96,96,PixelFormats.Pbgra32,null,output,FieldSize*4);
        paint.Freeze();lastTexture=id;texture=paint;
        return paint;
    }
    public sealed class Pose{ 
        public ushort X,Y,Inner,Outer; 
        public byte Fire;
        readonly Design theme;
        public Color[] Ramp=new Color[RampSize];
        public Pose(Design d,double time){
            theme=d;
            var p=d.Parts["Gauge"];double s=p.Size*.01;
            double u=Math.Clamp(time,0,1);
            // Anticipation, contact, release, overshoot and a long quiet tail.
            // Only the light contracts. The opaque core always grows so a
            // previously black region never has to be read from the display.
            double e=u<.117?Artist.Join(u,0,.117,0,.003,0,.053):
                     u<.246?Artist.Join(u,.117,.246,.003,.082,.053,1.15):
                     u<.519?Artist.Join(u,.246,.519,.082,.552,1.15,1.88):
                     u<.704?Artist.Join(u,.519,.704,.552,.838,1.88,1.02):
                     Artist.Join(u,.704,1,.838,1,1.02,0);
            double inhale=Bell(u,.108,.053)*Curve(0,.079,u);
            double ignite=Bell(u,.228,.087);
            double velocity=Curve(.097,.35,u)*(1-Curve(.59,.97,u));
            double r0=133.15*s;
            double radius=Lerp(r0,767,e);
            double width=(26-6.4*inhale)*s+37*ignite+59*velocity+36*e;
            double travel=e;
            double x=Lerp(p.X+216.5*s,640,travel),y=Lerp(p.Y+234*s,400,travel);
            X=(ushort)Math.Round(x*16);Y=(ushort)Math.Round(y*16);
            Inner=(ushort)Math.Round(radius*16);Outer=(ushort)Math.Round((radius+width)*16);
            Color amber=Artist.Parse(d.Colors["ProgressB"]),fire=Artist.Parse(d.Colors["OuterGlow"]);
            double power=(1-Curve(.50,.931,u))*(1-.18*inhale+.17*ignite);
            double bloom=d.Glow?d.Light*.01:0;
            Fire=(byte)Math.Round(247*Curve(.121,.218,u)*(1-Curve(.49,.857,u))*bloom);
            double split=1-Curve(.03,.166,u);
            double soft=.039+.030*velocity+.057*e+.045*ignite;
            for(int j=0;j<Ramp.Length;j++){
                // Interpolate in squared radius to avoid square roots on a
                // per-pixel basis in firmware. The edge becomes a penumbra.
                double v=j/(double)(Ramp.Length-1);
                // The two original bands pull together at ignition. A finer
                // leading shock ring separates, then vanishes ahead of the sun.
                double edge=.33+.30*split-.056*inhale+.076*Bell(u,.41,.13);
                double shockPhase=Curve(.145,.40,u);
                double shockEdge=.37+.475*shockPhase;
                double afterEdge=.196+.066*Curve(.26,.74,u);
                double filament=Bell(v,edge,soft);
                double echo=Bell(v,.329,.035+.025*(1-split))*split*.91;
                double shock=Bell(v,shockEdge,.020+.038*u)*Curve(.13,.218,u)*(1-Curve(.31,.61,u));
                double after=Bell(v,afterEdge,.013+.018*u)*Curve(.20,.37,u)*(1-Curve(.52,.82,u));
                double heat=power*(filament+echo+shock*.96+after*.84);
                double glow=power*bloom*(.84*Bell(v,edge,.179)+.26*Bell(v,.27,.31)+.63*ignite*Bell(v,.47,.37)+.32*shock);
                double white=power*((.95+.23*ignite)*Bell(v,edge,soft*.42)+.82*Bell(v,.329,.018)*split+.59*shock+.37*after);
                double alpha=(1-Curve(.42+.408*split,1,v))*Curve(0,.049,u);
                alpha=Math.Max(alpha,Math.Clamp(shock*.98,0,1));
                byte channel(double b)=>(byte)Math.Clamp(Math.Round(b),0,255);
                double t=Curve(0,.103,v);
                Ramp[j]=Color.FromArgb(channel(255*alpha),
                    channel(t*(fire.R*glow+amber.R*heat+211*white)),
                    channel(t*(fire.G*glow*.70+amber.G*heat+170*white)),
                    channel(t*(fire.B*glow*.40+amber.B*heat+174*white)));
            }
        }
        public void Draw(DrawingContext ctx){
            var center=new Point(X/16.0,Y/16.0);
            double r=Outer/16.0,z=Inner/(double)Outer;
            var band=new RadialGradientBrush{MappingMode=BrushMappingMode.Absolute,Center=center,GradientOrigin=center,RadiusX=r,RadiusY=r};
            band.GradientStops.Add(new GradientStop(Colors.Black,0));
            for(int j=0;j<Ramp.Length;j++){
                double q=j/(double)(Ramp.Length-1);
                band.GradientStops.Add(new GradientStop(Ramp[j],Math.Sqrt(z*z+q*(1-z*z))));
            }
            band.Freeze();
            ctx.DrawEllipse(band,null,center,r,r);
            if(Fire>0){
                ctx.PushOpacity(Fire/255.0);
                ctx.DrawImage(Plasma(theme),new Rect(center.X-r,center.Y-r,r*2,r*2));
                ctx.Pop();
            }
        }
        public void Write(BinaryWriter b){
            b.Write(X);b.Write(Y);b.Write(Inner);b.Write(Outer);
            foreach(Color c in Ramp){b.Write(c.B);b.Write(c.G);b.Write(c.R);b.Write(c.A);}
            b.Write(Fire);b.Write((byte)0);b.Write((ushort)0);
        }
    }
    public static void Append(BinaryWriter b,Design d,int delay){
        int count=Positions(delay);
        b.Write(Encoding.ASCII.GetBytes("GUVSOL01"));
        b.Write((ushort)count);b.Write((ushort)(delay-Duration(delay)));
        b.Write((ushort)RampSize);b.Write((ushort)FieldSize);
        for(int j=1;j<=count;j++)new Pose(d,j/(double)count).Write(b); 
        b.Write(Palette(d));b.Write(field.Value);
    }
 }
 public sealed partial class Artist {
    BitmapSource quietSky;
    // Resolve the dashboard into the same star field, with no changing
    // text under the edge of the wave. Prepared once, never on a play tick.
    void PrepareQuietSky(){
        if(quietSky!=null || !Totality.Enabled(t))return;
        DrawingContext saved=dc;
        try{
            quietSky=Raster(()=>{
                if(t.Backdrop=="Starfield")Starfield(false);else Backdrop();
                Layer("Gauge",()=>{
                    EclipseStatic(false);
                    EclipseDynamic(1,28,0,"","","",false);
                });
            });
        }finally{dc=saved;}
    }
    public void WarmEnding(){PrepareQuietSky();}
    void EclipseHandoff(double at){
        var layer=t.Parts["Gauge"];
        double s=layer.Size*.01;
        double x=layer.X+cx*s,y=layer.Y+cy*s;
        double c=Clamp01(at/Totality.Contact);
        // A moment at 100%, followed by the last point of sunlight.
        double clear=Clamp01((c-Totality.Quiet)/(1-Totality.Quiet));
        if(clear>0){
            PrepareQuietSky();
            dc.PushOpacity(clear);
            dc.DrawImage(quietSky,new Rect(0,0,1280,800));dc.Pop();
        }
        double cover=Easing(.34,.87,c);
        if(cover>0)Circle(x,y,139.25*s,B("#000000",cover));
        double sweep=Clamp01((at-Totality.Contact)/(1-Totality.Contact));
        double intensity=Easing(.072,.736,c)*(1-.28*Easing(.84,1,c));
        if(intensity>0){
            var p=At(x,y,MidTrack*s,Start);
            if(t.Glow){
                Light(p.X,p.Y,54*s,46*s,"OuterGlow",.66*intensity);
                Light(p.X,p.Y,27*s,24*s,"LogoA",.96*intensity);
                Light(p.X,p.Y,13*s,13*s,"#FFFDE1",.98*intensity);
                Ray(p.X,p.Y,145*s,0,"ProgressB",.76*intensity,1.4*s);
                Ray(p.X,p.Y,94*s,0,"#FFF7DF",.76*intensity,.78*s);
                for(int i=-8;i<=8;i++){
                    if(i==0)continue;
                    double j=Math.Abs(i);
                    double delay=.039*j;
                    double curl=Easing(delay,delay+.51,c);
                    double degrees=Start+i*(7.75-5.70*curl);
                    var q=At(x,y,(142.5+17.0*(1-curl))*s,degrees);
                    double light=intensity*(1.07-.095*j)*Easing(delay,delay+.18,c);
                    if(light<=.01)continue;
                    Light(q.X,q.Y,7*s,7*s,"Accent",light*.76);
                    Circle(q.X,q.Y,s*light*2.1,B("#FFFEDB",light));
                }
            }
            // An asymmetric starburst trails the final contact as the
            // crescent thins. All rays stay local to the upper limb.
            if(t.Glow){
                double wind=Easing(.06,.55,c)*(1-Easing(.65,1,c));
                double delta=wind*22;
                Ray(p.X,p.Y,(26+delta)*s,(13+delta)*s,"LogoA",.62*wind,1.04*s);
                Ray(p.X,p.Y,(31+delta)*s,-(22+delta*.62)*s,"Accent",.51*wind,1.25*s);
            }
            Spark(p,(33+c*62)*s,(20+c*16)*s,"LogoA",intensity);
        }
        if(sweep>0)new Totality.Pose(t,sweep).Draw(dc);
    }
 }
}
