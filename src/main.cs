using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using _3D_Graphics;


class MainWindow : Form
{
    public static void Main()
    {
        MyForm mf = new MyForm();
        Application.Run(mf);
    }
}

class MyForm : Form
{
    public float rad;       //回転角度
    public float [,] zs;    //奥行判定変数
    Position[] tr = new Position []
    {
        new Position(-50, -150, -60),
        new Position(0, 150, -60),
        new Position(150, -100, -60),
        new Position(50, 150, 60),
        new Position(0, -150, 60),
        new Position(-150, 100, -80)
    };

    Face[] faces = new Face []
    {
        new Face(0, 1, 2),
        new Face(3, 4, 5)
    };
    private pmx_reader reader = new pmx_reader();

    public MyForm()
    {
        DoubleBuffered = true;
        Text = "3D GraPhics";
        Width = 500;
        Height = 830;

        //PMXファイル読み取り
        reader.reader();

        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        //timer.Interval = 30;
        timer.Tick += Timer_Tick;
        timer.Start();
        Paint += new PaintEventHandler(Drawing);
        zs = new float [ClientSize.Width, ClientSize.Height];

        
    }

    public void Timer_Tick(object sender, EventArgs e)
    {
        if(rad >= 2 * Math.PI) rad = 0;
        rad += 0.05f;

        Invalidate();
    }
    
    public void Drawing(object sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Bitmap bmp = new Bitmap(ClientSize.Width, ClientSize.Height);

        //光ベクトル
        Position light = new Position(0, 0, 1);

        Color [] rgb = {
            Color.SkyBlue,
            Color.Red
        };
        

        //zs変数の初期値設定
        for(int i = 0; i < zs.GetLength(0); i++)
            for(int j = 0; j < zs.GetLength(1); j++)
                zs[i, j] = float.MaxValue;

        BitmapData bmpData = bmp.LockBits(
            new Rectangle(0, 0, bmp.Width, bmp.Height),
            ImageLockMode.ReadWrite,
            PixelFormat.Format32bppArgb
        );

        //平行移動量
        //Position offset = new Position(250f, 750, 0);
        Position offset = new Position(250, 350, 0);

        Position[] vrotate = new Position[reader.vertices.Length];

        //回転処理
        //reader.vertices.Length
        for(int i = 0; i < 6; i++)
        {
            //vrotate[i] = reader.vertices[i];
            vrotate[i] = tr[i];

            Rotate(ref vrotate[i], offset, 1);
        }
        
        //reader.faces.GetLength(0)
        for(int i = 0; i < 2; i++)
        {
            Position[] vs =
            {
                vrotate[faces[i].vs[0]],
                vrotate[faces[i].vs[1]],
                vrotate[faces[i].vs[2]]
                //vrotate[reader.faces[i].vs[0]],
                //vrotate[reader.faces[i].vs[1]],
                //vrotate[reader.faces[i].vs[2]],
            };

            /*for(int j = 0; j < 3; j++)
                e.Graphics.DrawLine(Pens.Black,
                        new PointF(vs[j].X, vs[j].Y),
                        new PointF(vs[(j + 1) % 3].X, vs[(j + 1) % 3].Y));
            //*/
            
            //輝度計算
            float k = ReflectionCoef(vs, light);

            //ポリゴン描画
            DrawPolygon(bmpData, vs, k, rgb[i]);
            
        }
        bmp.UnlockBits(bmpData);
        e.Graphics.DrawImage(bmp, 0, 0);
        
        /*
        if(triangle.Vertices[0].Y <= y &&  y <= triangle.Vertices[1].Y)
        {
            x1 = triangle.Vertices[0].X + (y - triangle.Vertices[0].Y) * (triangle.Vertices[1].X - triangle.Vertices[0].X) / (triangle.Vertices[1].Y / triangle.Vertices[0].Y);
        }
        if(triangle.Vertices[1].Y <= y &&  y <= triangle.Vertices[2].Y)
        {
            x1 = triangle.Vertices[1].X + (y - triangle.Vertices[1].Y) * (triangle.Vertices[2].X - triangle.Vertices[1].X) / (triangle.Vertices[2].Y / triangle.Vertices[1].Y);
        }
        if(triangle.Vertices[0].Y <= y &&  y <= triangle.Vertices[2].Y)
        {
            x2 = triangle.Vertices[0].X + (y - triangle.Vertices[0].Y) * (triangle.Vertices[2].X - triangle.Vertices[0].X) / (triangle.Vertices[2].Y / triangle.Vertices[0].Y);
        }*/

    }

    //回転アルゴリズム
    public void Rotate(ref Position vs, Position offset, float scale)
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
    public float ReflectionCoef(Position []vs, Position light)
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
    public unsafe void DrawPolygon(BitmapData bmpdt, Position []vs, float k, Color rgb)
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
