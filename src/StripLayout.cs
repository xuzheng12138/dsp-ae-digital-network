using System;
namespace AE {
    internal sealed class StripLayout {
        // Two banks leave a clear corridor for the native building mode caption.
        internal static readonly int[] Order={0,1,2,3,8,4,5,6,7,9};
        internal readonly float Pitch,Lift,Height,Gap;
        internal StripLayout(float step,float buttonHeight,float labelWidth){
            Pitch=step;Height=Math.Max(step,buttonHeight)+2;
            Lift=Height+9;
            Gap=Math.Max(132f,labelWidth+26f);
        }
        internal float Offset(int i){
            float fromCenter=i<5?4.5f-i:i-4.5f;
            return (i<5?-1:1)*(Gap*.5f+Pitch*fromCenter);
        }
        internal float BankCenter {get{return (Gap+5*Pitch)*.5f;}}
    }
}
