using System;
using System.CodeDom;
using System.Drawing;
using System.Drawing.Imaging;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using _3D_Graphics;


class MainWindow : Form
{
    [STAThread]
    public static void Main()
    {
        SettingForm setting = new SettingForm();
        setting.Show();

        MyForm mf = new MyForm();
        Application.Run(mf);
        

    }
}

public partial class MyForm : Form
{
    public float rad;       //回転角度
    public float [,] zs;    //奥行判定変数
    public static int wireframe_f;
    public static int reflection_f = 1;


    private pmx_reader reader = new pmx_reader();

    public MyForm()
    {
        DoubleBuffered = true;
        Text = "3D GraPhics";
        Width = 500;
        Height = 830;

        Menu_UI();


        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        //timer.Interval = 30;
        timer.Tick += Timer_Tick;
        timer.Start();
        Paint += new PaintEventHandler(Drawing);
        
        //平行移動量
        Global.offset = new Position(250, 350, 0);

        //拡大倍率
        Global.scale = 1;

        reader.vertices = new Position [6]
        {
            new Position(-50, -150, -60),
            new Position(0, 150, -60),
            new Position(150, -100, -60),
            new Position(50, 150, 60),
            new Position(0, -150, 60),
            new Position(-150, 100, -80)
        };

        reader.faces = new Face [2]
        {
            new Face(0, 1, 2),
            new Face(3, 4, 5)
        };
        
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
        mdl_lib.init(ClientSize.Width, ClientSize.Height);

        //光ベクトル
        Position light = new Position(0, 0, 1);

        Color [] rgb = {
            Color.SkyBlue,
            Color.Red
        };

        BitmapData bmpData = bmp.LockBits(
            new Rectangle(0, 0, bmp.Width, bmp.Height),
            ImageLockMode.ReadWrite,
            PixelFormat.Format32bppArgb
        );


        Position[] vrotate = new Position[reader.vertices.Length];

        //回転処理
        //reader.vertices.Length
        for(int i = 0; i < reader.vertices.Length; i++)
        {
            vrotate[i] = reader.vertices[i];
            //vrotate[i] = tr[i];

            mdl_lib.rotate(ref vrotate[i], rad, Global.offset, Global.scale);
        }
        
        //reader.faces.GetLength(0)
        for(int i = 0; i < reader.faces.Length; i++)
        {
            Position[] vs =
            {
                vrotate[reader.faces[i].vs[0]],
                vrotate[reader.faces[i].vs[1]],
                vrotate[reader.faces[i].vs[2]],
            };

            if (wireframe_f == 1)
            {
                for(int j = 0; j < 3; j++)
                    e.Graphics.DrawLine(Pens.Black,
                            new PointF(vs[j].X, vs[j].Y),
                            new PointF(vs[(j + 1) % 3].X, vs[(j + 1) % 3].Y));
            }
            else
            {
                //輝度計算
                float k = (reflection_f == 1)? mdl_lib.reflection_coef(vs, light) : 1;

                //ポリゴン描画
                if (reader.faces.Length == 2)   mdl_lib.draw_polygon(bmpData, vs, k, rgb[i]);
                else                            mdl_lib.draw_polygon(bmpData, vs, k, rgb[0]);  
            }
            
            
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
}

public class SettingForm : Form
{

    private MyForm parent;
    public SettingForm()
    {
        Text = "Setting";

        CheckBox cb_wf = new CheckBox();
        cb_wf.Text = "Wireframe";
        cb_wf.Location = new Point(10, 10);
        cb_wf.CheckedChanged += new EventHandler(cb_checked);
        Controls.Add(cb_wf);

        CheckBox cb_rf = new CheckBox();
        cb_rf.Text = "Reflection";
        cb_rf.Checked = true;
        cb_rf.Location = new Point(10, 10 + cb_wf.Height);
        cb_rf.CheckedChanged += new EventHandler(cb_checked);
        Controls.Add(cb_rf);

    }

    static void cb_checked(object sender, EventArgs e)
    {
        CheckBox cb = (CheckBox)sender;

        switch (cb.Text)
        {
            case "Wireframe":
                MyForm.wireframe_f = (cb.Checked) ?  1 : 0;
            break;
            case "Reflection":
                MyForm.reflection_f = (cb.Checked) ? 1 : 0;
            break;
        }
        

    }
}
