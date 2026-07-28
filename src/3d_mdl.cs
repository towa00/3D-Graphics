using System.Drawing.Imaging;
using System.Numerics;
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
    public static float reflection_coef_vertex(Vertex v, Position light)
    {
        Position n = v.pseudoNomal;

        float len = MathF.Sqrt(
            n.X * n.X +
            n.Y * n.Y +
            n.Z * n.Z
        );

        if(len == 0) return 0;

        n.X /= len;
        n.Y /= len;
        n.Z /= len;

        float k = 
            n.X * light.X +
            n.Y * light.Y +
            n.Z * light.Z;

        return MathF.Max(0, k);
    }

    public static float reflection_coef_face(Vertex []vs, Position light)
    {
        //法線ベクトル算出
        Position a = new Position(
            vs[1].pos.X - vs[0].pos.X,
            vs[1].pos.Y - vs[0].pos.Y,
            vs[1].pos.Z - vs[0].pos.Z
        );
        Position b = new Position(
            vs[2].pos.X - vs[0].pos.X,
            vs[2].pos.Y - vs[0].pos.Y,
            vs[2].pos.Z - vs[0].pos.Z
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
    public static unsafe void draw_polygon(BitmapData bmpdt, Vertex []vs, float ambient, Color rgb, bool gouraud)
    {
        byte* ptr = (byte*)bmpdt.Scan0;

        float k1 = 0.0f;
        float k2 = 0.0f;
        float k;

        //Y座標を基準に降順に並び替え
        Array.Sort(vs, (a, b) => a.pos.Y.CompareTo(b.pos.Y));
        
        //三角形判定
        if(vs[0].Equals(vs[2])) return;

        Color color = Color.Empty;

        if (!gouraud)
        {
            k = MathF.Max(0, vs[0].light);
            k = ambient + (1.0f - ambient) * k;

            color = Color.FromArgb(
                255,
                Math.Clamp((int)(rgb.R * k), 0, 255),
                Math.Clamp((int)(rgb.G * k), 0, 255),
                Math.Clamp((int)(rgb.B * k), 0, 255));
        }   

        
        for(int y = (int)MathF.Ceiling(vs[0].pos.Y); y < (int)MathF.Ceiling(vs[2].pos.Y); y++)
        {
            int p = (y > vs[1].pos.Y && !(vs[1].Equals(vs[2]))) ? 1 : 0;
            float x1 = vs[p].pos.X + (y - vs[p].pos.Y) * (vs[p + 1].pos.X - vs[p].pos.X) / (vs[p + 1].pos.Y - vs[p].pos.Y);
            float z1 = vs[p].pos.Z + (y - vs[p].pos.Y) * (vs[p + 1].pos.Z - vs[p].pos.Z) / (vs[p + 1].pos.Y - vs[p].pos.Y);
            float x2 = vs[0].pos.X + (y - vs[0].pos.Y) * (vs[2].pos.X - vs[0].pos.X) / (vs[2].pos.Y - vs[0].pos.Y);
            float z2 = vs[0].pos.Z + (y - vs[0].pos.Y) * (vs[2].pos.Z - vs[0].pos.Z) / (vs[2].pos.Y - vs[0].pos.Y);

            x1 = MathF.Min(MathF.Max(vs[p].pos.X, vs[p + 1].pos.X), MathF.Max(MathF.Min(vs[p].pos.X, vs[p + 1].pos.X), x1)); // 計算誤差対策
            x2 = MathF.Min(MathF.Max(vs[0].pos.X, vs[2].pos.X), MathF.Max(MathF.Min(vs[0].pos.X, vs[2].pos.X), x2));
            z1 = Math.Clamp(z1, MathF.Min(vs[p].pos.Z, vs[p + 1].pos.Z), MathF.Max(vs[p].pos.Z, vs[p + 1].pos.Z));
            z2 = Math.Clamp(z2, MathF.Min(vs[0].pos.Z, vs[2].pos.Z), MathF.Max(vs[0].pos.Z, vs[2].pos.Z));
            
            if(gouraud){
                k1 = vs[p].light + (y - vs[p].pos.Y) * (vs[p + 1].light - vs[p].light) / (vs[p + 1].pos.Y - vs[p].pos.Y);
                k2 = vs[0].light + (y - vs[0].pos.Y) * (vs[2].light - vs[0].light) / (vs[2].pos.Y - vs[0].pos.Y);

                k1 = Math.Clamp(k1, 0.0f, 1.0f);
                k2 = Math.Clamp(k2, 0.0f, 1.0f);
            }
            
            
            for(int x  = (int)MathF.Ceiling(Math.Min(x1, x2)); x < (int)MathF.Ceiling(Math.Max(x1, x2)); x++)
            {
                if ((uint)x >= (uint)bmpdt.Width ||
                    (uint)y >= (uint)bmpdt.Height)
                    continue;

                //奥行計算
                float z = x2 == x1 ? z1 : z1 + (x - x1) * (z2 - z1) / (x2 - x1);
                if (gouraud)
                {
                    k = (gouraud) ? x2 == x1 ? k1 : k1 + (x - x1) * (k2 - k1) / (x2 - x1) : vs[0].light;
                } else{
                    k = vs[0].light;
                }

                //環境光
                k = MathF.Max(0, k);
                k = ambient + (1.0f - ambient) * k;
        
                if(z > zs[x, y]) continue;


                zs[x, y] = z;

                int index = y * bmpdt.Stride + x * 4;
                
                if(gouraud){
                    color = Color.FromArgb(
                        255,
                        Math.Clamp((int)(rgb.R * k), 0, 255),
                        Math.Clamp((int)(rgb.G * k), 0, 255),
                        Math.Clamp((int)(rgb.B * k), 0, 255));
                }

                ptr[index + 0] = color.B;
                ptr[index + 1] = color.G;
                ptr[index + 2] = color.R;
                ptr[index + 3] = 255;
            } 
        }
    }
    /*public static unsafe void draw_polygon(BitmapData bmpdt, Vertex []vs, float k, Color rgb)
    {
        byte* ptr = (byte*)bmpdt.Scan0;

        //Y座標を基準に降順に並び替え
        Array.Sort(vs, (a, b) => a.pos.Y.CompareTo(b.pos.Y));
        
        //三角形判定
        if(vs[0].Equals(vs[2])) return;
        
        var color = rgb;
        color = Color.FromArgb(255, (int)(color.R * k), (int)(color.G * k), (int)(color.B * k));
        
        for(int y = (int)MathF.Ceiling(vs[0].pos.Y); y < (int)MathF.Ceiling(vs[2].pos.Y); y++)
        {
            int p = (y > vs[1].pos.Y && !(vs[1].Equals(vs[2]))) ? 1 : 0;
            float x1 = vs[p].pos.X + (y - vs[p].pos.Y) * (vs[p + 1].pos.X - vs[p].pos.X) / (vs[p + 1].pos.Y - vs[p].pos.Y);
            float z1 = vs[p].pos.Z + (y - vs[p].pos.Y) * (vs[p + 1].pos.Z - vs[p].pos.Z) / (vs[p + 1].pos.Y - vs[p].pos.Y);
            float x2 = vs[0].pos.X + (y - vs[0].pos.Y) * (vs[2].pos.X - vs[0].pos.X) / (vs[2].pos.Y - vs[0].pos.Y);
            float z2 = vs[0].pos.Z + (y - vs[0].pos.Y) * (vs[2].pos.Z - vs[0].pos.Z) / (vs[2].pos.Y - vs[0].pos.Y);
            
            x1 = MathF.Min(MathF.Max(vs[p].pos.X, vs[p + 1].pos.X), MathF.Max(MathF.Min(vs[p].pos.X, vs[p + 1].pos.X), x1)); // 計算誤差対策
            x2 = MathF.Min(MathF.Max(vs[0].pos.X, vs[2].pos.X), MathF.Max(MathF.Min(vs[0].pos.X, vs[2].pos.X), x2));
            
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
    }*/
}