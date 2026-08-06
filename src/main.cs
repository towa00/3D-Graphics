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

        //setting.Show();

        MyForm mf = new MyForm();
        Application.Run(mf);
    }
}

public partial class MyForm : Form
{
    private SettingForm setting;
    
    public float rad;       //回転角度
    public float [,] zs;    //奥行判定変数
    public static bool wireframe_f = false;
    public static bool reflection_f = true;
    public static bool gouraud_f = false;
    public static bool texture_f = false;

    private pmx_reader reader = new pmx_reader();

    public MyForm()
    {
        setting = new SettingForm(this);
        setting.Show();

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

        reader.vertices = new Vertex[]
        {
            new Vertex(-50, -150, -60),
            new Vertex(0,    150, -60),
            new Vertex(150, -100, -60),
            new Vertex(50,   150,  60),
            new Vertex(0,   -150,  60),
            new Vertex(-150, 100, -80)
        };

        reader.faces = new Face []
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
    

    //キー入力
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch(e.KeyCode.ToString()){
            case "A":
                Global.offset.X--;
            break;
            case "D":
                Global.offset.X++;
            break;
            case "S":
                Global.offset.Y++;
            break;
            case "W":
                Global.offset.Y--;
            break;
        }

        Invalidate();
    }

    //描画処理
    public void Drawing(object sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;

        Vertex[] vrotate = new Vertex[reader.vertices.Length];

        Bitmap bmp = new Bitmap(ClientSize.Width, ClientSize.Height);
        mdl_lib.init(ClientSize.Width, ClientSize.Height);

        //光ベクトル
        Position light = new Position(-0.5f, -0.8f, -1.0f);

        Color [] rgb = {
            Color.SkyBlue,
            Color.Red
        };

        BitmapData bmpData = bmp.LockBits(
            new Rectangle(0, 0, bmp.Width, bmp.Height),
            ImageLockMode.ReadWrite,
            PixelFormat.Format32bppArgb
        );

        //回転処理
        for(int i = 0; i < reader.vertices.Length; i++)
        {
            vrotate[i] = reader.vertices[i];

            mdl_lib.rotate(ref vrotate[i].pos, "yaw", rad, Global.offset, Global.scale);

            vrotate[i].invZ = 1.0f / vrotate[i].pos.Z;
            vrotate[i].uOverZ = vrotate[i].uv.X * vrotate[i].invZ;
            vrotate[i].vOverZ = vrotate[i].uv.Y * vrotate[i].invZ;

        }

        //光ベクトルの回転
        if(reader.faces.Length != 2) mdl_lib.rotate(ref light, "yaw", -rad, new Position(0, 0, 0), 1);
        
        
        for(int i = 0; i < reader.faces.Length; i++)
        {

            Vertex[] vs =
            {
                vrotate[reader.faces[i].vs[0]],
                vrotate[reader.faces[i].vs[1]],
                vrotate[reader.faces[i].vs[2]],
            };

            if (wireframe_f)
            {
                for(int j = 0; j < 3; j++)
                    e.Graphics.DrawLine(Pens.Black,
                            new PointF(vs[j].pos.X, vs[j].pos.Y),
                            new PointF(vs[(j + 1) % 3].pos.X, vs[(j + 1) % 3].pos.Y));
            } else {
                //輝度計算
                if (MyForm.gouraud_f)
                {
                    for(int j = 0; j < 3; j++)
                        vs[j].light = (reflection_f)? mdl_lib.reflection_coef_vertex(vs[j], light) : 1;
                } else{
                    float faceLight = (reflection_f)? mdl_lib.reflection_coef_face(vs, light) : 1;             

                    vs[0].light = faceLight;
                    vs[1].light = faceLight;
                    vs[2].light = faceLight;
                }

                //ポリゴン描画
                if(reader.faces.Length != 2){
                    if (reader.materials[reader.faces[i].materialIndex].name == "Hair_Outline")  continue;//Debug
                
                }
                if (reader.faces.Length == 2)   mdl_lib.draw_polygon(bmpData, vs, 0.5f, null, rgb[i], MyForm.gouraud_f);
                else                            mdl_lib.draw_polygon(bmpData, vs, 0.5f, reader.materials[reader.faces[i].materialIndex].texData, (texture_f) ? Color.Empty : Color.SkyBlue, MyForm.gouraud_f);  

            }            
        }
        bmp.UnlockBits(bmpData);
        e.Graphics.DrawImage(bmp, 0, 0);
    }

    public void UpdateTransparentMode(bool f)
    {
        if (f)
        {
            menustrip.Visible = false;
            TransparencyKey = BackColor;
            FormBorderStyle = FormBorderStyle.None;
        }else {
            menustrip.Visible = true;
            TransparencyKey = Color.Empty;
            FormBorderStyle = FormBorderStyle.Sizable;
        }
    }
}

public class SettingForm : Form
{

    private MyForm parent;
    public SettingForm(MyForm parent)
    {
        this.parent = parent;
        Text = "Setting";
        this.FormClosing += SettingForm_FormClosing;

        CheckBox cb_tr = new CheckBox();
        cb_tr.Text = "Transparent";
        cb_tr.Location = new Point(10, 10);
        cb_tr.CheckedChanged += new EventHandler(cb_checked);
        Controls.Add(cb_tr);

        CheckBox cb_wf = new CheckBox();
        cb_wf.Text = "Wireframe";
        cb_wf.Location = new Point(10, cb_tr.Location.Y + cb_tr.Height);
        cb_wf.CheckedChanged += new EventHandler(cb_checked);
        Controls.Add(cb_wf);

        CheckBox cb_rf = new CheckBox();
        cb_rf.Text = "Reflection";
        cb_rf.Checked = true;
        cb_rf.Location = new Point(10, cb_wf.Location.Y + cb_wf.Height);
        cb_rf.CheckedChanged += new EventHandler(cb_checked);
        Controls.Add(cb_rf);

        CheckBox cb_gs = new CheckBox();
        cb_gs.Size = new Size(180, 20);
        cb_gs.Text = "Gouraud shading";
        cb_gs.Location = new Point(10, cb_rf.Location.Y + cb_rf.Height);
        cb_gs.CheckedChanged += new EventHandler(cb_checked);
        Controls.Add(cb_gs);

        CheckBox cb_tm = new CheckBox();
        cb_tm.Size = new Size(180, 20);
        cb_tm.Text = "Texture mapping";
        cb_tm.Location = new Point(10, cb_gs.Location.Y + cb_gs.Height);
        cb_tm.CheckedChanged += new EventHandler(cb_checked);
        Controls.Add(cb_tm);
    }

    void cb_checked(object sender, EventArgs e)
    {
        CheckBox cb = (CheckBox)sender;

        switch (cb.Text)
        {
            case "Transparent":
                parent.UpdateTransparentMode(cb.Checked);
            break;
            case "Wireframe":
                MyForm.wireframe_f = (cb.Checked) ?  true : false;
            break;
            case "Reflection":
                MyForm.reflection_f = (cb.Checked) ? true : false;
            break;
            case "Gouraud shading":
                MyForm.gouraud_f = (cb.Checked) ? true : false;
            break;
            case "Texture mapping":
                MyForm.texture_f = (cb.Checked) ? true : false;
            break;
        }
    }
    private void SettingForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        // 閉じる処理をキャンセル
        e.Cancel = true;
    }
}
