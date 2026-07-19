using System.Drawing.Imaging;
using _3D_Graphics;

public static class mdl_lib
{
    public static float [,] zs;    //奥行判定変数

    //モデル初期化
    public static void init(long width, long height)
    {
        zs = new float [width, height];

        //zs変数の初期値設定
        for(int i = 0; i < zs.GetLength(0); i++)
            for(int j = 0; j < zs.GetLength(1); j++)
                zs[i, j] = float.MaxValue;
    }

    //回転アルゴリズム
    public static void rotate(ref Position vs, float rad, Position offset, float scale)
    {
        Position pt = new Position(
            vs.X,
            vs.Y,
            vs.Z
        );

        vs.X = pt.Z * MathF.Sin(rad) + pt.X * MathF.Cos(rad);
        vs.Z = pt.Z * MathF.Cos(rad) - pt.X * MathF.Sin(rad);

        //vs.Y = pt.Z * MathF.Sin(rad) + pt.Y * MathF.Cos(rad);
        //vs.Z = pt.Z * MathF.Cos(rad) - pt.Y * MathF.Sin(rad);
        
        //vs.Y = pt.X * MathF.Sin(rad) + pt.Y * MathF.Cos(rad);
        //vs.X = pt.X * MathF.Cos(rad) - pt.Y * MathF.Sin(rad);

        vs.X *= scale;
        vs.Y *= scale;
        vs.Z *= scale;
        
        vs.X += offset.X;
        vs.Y += offset.Y;
        vs.Z += offset.Z;
    }

    //輝度計算
    public static float reflection_coef(Position []vs, Position light)
    {
        //法線ベクトル算出
        Position a = new Position(
            vs[1].X - vs[0].X,
            vs[1].Y - vs[0].Y,
            vs[1].Z - vs[0].Z
        );
        Position b = new Position(
            vs[2].X - vs[0].X,
            vs[2].Y - vs[0].Y,
            vs[2].Z - vs[0].Z
        );
        float n = MathF.Sqrt(MathF.Pow(a.Y*b.Z - a.Z*b.Y, 2) + MathF.Pow(a.Z*b.X - a.X*b.Z, 2) + MathF.Pow(a.X*b.Y - a.Y*b.X, 2));
        Position normal = new Position(
            (a.Y*b.Z - a.Z*b.Y)/n,
            (a.Z*b.X - a.X*b.Z)/n,
            (a.X*b.Y - a.Y*b.X)/n
        );

        return MathF.Abs(light.X*normal.X + light.Y*normal.Y + light.Z*normal.Z);
    }

    //三角形描画
    public static unsafe void draw_polygon(BitmapData bmpdt, Position []vs, float k, Color rgb)
    {
        byte* ptr = (byte*)bmpdt.Scan0;

        //Y座標を基準に降順に並び替え
        Array.Sort(vs, (a, b) => a.Y.CompareTo(b.Y));
        
        //三角形判定
        if(vs[0].Equals(vs[2])) return;
        
        var color = rgb;
        color = Color.FromArgb(255, (int)(color.R * k), (int)(color.G * k), (int)(color.B * k));
        
        for(int y = (int)MathF.Ceiling(vs[0].Y); y < (int)MathF.Ceiling(vs[2].Y); y++)
        {
            int p = (y > vs[1].Y && !(vs[1].Equals(vs[2]))) ? 1 : 0;
            float x1 = vs[p].X + (y - vs[p].Y) * (vs[p + 1].X - vs[p].X) / (vs[p + 1].Y - vs[p].Y);
            float z1 = vs[p].Z + (y - vs[p].Y) * (vs[p + 1].Z - vs[p].Z) / (vs[p + 1].Y - vs[p].Y);
            float x2 = vs[0].X + (y - vs[0].Y) * (vs[2].X - vs[0].X) / (vs[2].Y - vs[0].Y);
            float z2 = vs[0].Z + (y - vs[0].Y) * (vs[2].Z - vs[0].Z) / (vs[2].Y - vs[0].Y);
            
            x1 = MathF.Min(MathF.Max(vs[p].X, vs[p + 1].X), MathF.Max(MathF.Min(vs[p].X, vs[p + 1].X), x1)); // 計算誤差対策
            x2 = MathF.Min(MathF.Max(vs[0].X, vs[2].X), MathF.Max(MathF.Min(vs[0].X, vs[2].X), x2));
            
            for(int x  = (int)MathF.Ceiling(Math.Min(x1, x2)); x < (int)MathF.Ceiling(Math.Max(x1, x2)); x++)
            {
                if ((uint)x >= (uint)bmpdt.Width ||
                    (uint)y >= (uint)bmpdt.Height)
                    continue;

                //奥行計算
                float z = x2 == x1 ? z1 : z1 + (x - x1) * (z2 - z1) / (x2 - x1);
                if(z > zs[x, y]) continue;


                zs[x, y] = z;

                int index = y * bmpdt.Stride + x * 4;

                ptr[index + 0] = color.B;
                ptr[index + 1] = color.G;
                ptr[index + 2] = color.R;
                ptr[index + 3] = 255;
            } 
        }
    }
}