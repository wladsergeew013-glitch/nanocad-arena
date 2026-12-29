namespace CadDustLab;

internal sealed partial class HarborPaint
{
    // Reuse the locks, ribs and stencils from the shipping kit. Paint and
    // exposed metal age differently; avoid tinting the entire scene brown.
    private void OldFreight(V[] points,int id)
    {
        foreach(var layer in Freight.Bake(points,n,mat,false,id))
        {
            int c=layer.Color;
            int red=c>>16,green=c>>8&255,blue=c&255;
            int faded=blue>red+20?0x8B6B50:green>blue+36?0x985032:0xA5704D;
            int amount=red>190&&green>176?32:47;
            static int Mix(int a,int b,int percent)=>a+(b-a)*percent/100;
            int aged=Mix(red,faded>>16,amount)<<16|
                Mix(green,faded>>8&255,amount)<<8|Mix(blue,faded&255,amount);
            art.Add(layer with{Color=aged});
        }
    }

    // One corrosion patch has a warm salt rim, layered oxide, dark exposed
    // steel and runs from the upper seam. Clip once to its own BSP face.
    private void Corrode(double x,double y,double w,double h,bool streaks)
    {
        bool cool=mat is "trawler" or "frost";
        int rim=cool?0xC67F4F:0xCF7840,red=cool?0x93492E:0x984223;
        int brown=Pick(0,1)<.5?0x612F26:0x753724;
        double extra=Pick(.10,.43),skew=Pick(-.27,.28);
        if(Pick(0,1)<.5)w=-w;
        Quad(x-w*.49,y+h*skew,x-w*.20,y+h*.34,x+w*.29,y+h*extra,x+w*.43,y-h*.47,rim,2230);
        Quad(x-w*.46,y+h*skew,x-w*.14,y+h*.27,x+w*.34,y+h*.14,x+w*.21,y-h*.51,red,2050);
        Quad(x-w*.35,y+h*skew,x-w*.09,y+h*.29,x+w*.13,y+h*.1,x+w*.06,y-h*.4,brown,1810);
        Tri(x-w*.16,y-h*.12,x+w*.22,y+h*.17,x+w*.47,y+h*skew,brown,1350);
        if(streaks)
        {
            double run=Math.Min(h*Pick(.7,3.4),70);
            double u=x+w*Pick(-.25,.04),drip=Pick(.7,2.4);
            Quad(u-2*drip,y,u+4*drip,y,u+drip,y-run*.71,u-drip,y-run,red,1850);
            Tri(u-drip,y,u+drip,y,u,y-run*.79,brown,1480);
            if(extra<.28)Tri(x+w*.12,y,x+w*.19,y-h*.04,x+w*.13,y-run*.67,0x572B25,990);
        }
        else
            Chips(x-w*.31,y-h*.29,Math.Abs(w)*.33,h*.26,0x442A26,1460);
        for(int i=0;i<3;i++)
        {
            double u=x+w*Pick(-.67,.66),v=y+h*Pick(-.8,.56);
            Chips(u,v,Pick(1,5),Pick(1,4),i==0?rim:brown,850);
        }
    }

    private void Weather(bool upright)
    {
        if(width<11||height<9)return;
        bool cargo=mat is "cargo" or "frost" or "crate";
        bool hull=mat is "wreck" or "keel" or "trawler";
        bool boom=mat is "gantry" or "hoist" or "oxide" or "spar";
        bool wall=mat is "warehouse" or "cabin" or "cab" or "bridge";
        if(!cargo&&!hull&&!boom&&!wall&&mat is not ("beacon" or "cistern" or "coping" or "awning"))return;
        double step=wall?132:boom?94:hull?107:76;
        // Wide salt stains along the foot of the wall and below old welds
        // remain visible at distance. Pitting is reserved for close views.
        if(upright&&b<5&&t>28)
        {
            for(double x=l;x<r;x+=step)
            {
                double tip=Pick(5,15),z=Pick(3,10),u=Pick(.13,.69);
                Quad(x,0,x+step,0,x+step,z,x,tip,0x61332B,2260);
                Quad(x,2,x+step,1,x+step*(u+.17),z*1.63,x+step*u,tip*1.37,0x874329,1400);
                Chips(x+step*Pick(.1,.8),Pick(1,5),Pick(8,24),Pick(2,7),0xBB7242,1210);
            }
        }
        int count=Math.Clamp((int)Math.Ceiling(width/step),1,10);
        if(cargo&&width>39)count++;
        for(int i=0;i<count;i++)
        {
            double u=l+(i+Pick(.14,.86))*width/count;
            double v=(!upright||i%3==1)?Pick(b,t):i%3==2?b+height*.17:t-height*.05;
            double w=Math.Min(width*1.16,Pick(21,72)),h=Math.Min(height*.8,Pick(11,39));
            Corrode(u,v,w,h,upright);
        }
        if(!upright)return;
        if((wall||hull||cargo)&&width>83&&height>59&&Pick(0,1)<.31)
        {
            // Torn sheet with a recessed, blackened inner lining. The
            // lining is still solid; through passages use cut geometry.
            double x=Pick(l+20,r-20),y=Pick(b+21,t-17);
            double w=Pick(12,32),h=Pick(12,24);
            if(Pick(0,1)<.46)
            {
                Corrode(x,y,w*1.5,h,true);
                Crack(x+.2*w,y,w*.2,-h*1.6,3.8,Iron,1290);
                return;
            }
            if(Pick(0,1)<.5)w=-w;
            Quad(x-w,y-h*.2,x-w*.37,y+h,x+w,y+h*.32,x+w*.4,y-h,0x673427,2210);
            Quad(x-w*.81,y,x-w*.23,y+h*.72,x+w*.83,y+h*.16,x+w*.35,y-h*.73,0x35282B,1830);
            Tri(x-w*.7,y,x-w*.91,y-h*.87,x+w*.32,y-h*.68,0xB16239,1670);
            Tri(x,y+h*.64,x+w*.36,y+h*.12,x+w*.93,y+h*.46,0xBD7045,1370);
            Stripe(x-w*.37,y-h*.45,x-w*.14,y+h*.68,3,0x6E4536,1550);
            Crack(x+w*.45,y+h*.21,w*.93,h*.63,2.4,0x4B3031,1190);
        }
    }
}
