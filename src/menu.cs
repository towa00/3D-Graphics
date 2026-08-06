using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;
using System.Drawing.Imaging;
using _3D_Graphics;

public partial class MyForm
{
    public MenuStrip menustrip = new MenuStrip();
    
    //メニュー表示関数
    public static ToolStripMenuItem CreateMenuItem(
        string txt,
        params ToolStripItem[] item)
    {
        ToolStripMenuItem menu = new ToolStripMenuItem(txt);
        menu.DropDownItems.AddRange(item);

        return menu;
    }

    public static ToolStripMenuItem CreateMenuItem(
        string txt,
        EventHandler handler)
    {
        ToolStripMenuItem item =
            new ToolStripMenuItem(txt);

        item.Click += handler;

        return item;
    }

    private void Menu_UI()
    {
        menustrip.Dock = DockStyle.Top;
        

        menustrip.Items.AddRange(new ToolStripItem[]
        {
            CreateMenuItem(
                "View",
                CreateMenuItem("3D triangle", TriangleClick),
                CreateMenuItem("PMX Model", PMXClick)
            ),
        });

        Controls.Add(menustrip);
        
    }

    void TriangleClick(object sender, EventArgs e)
    {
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

    void PMXClick(object sender, EventArgs e)
    {
        using(OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.InitialDirectory = Application.StartupPath;
            dlg.Filter = "PMXファイル (*.pmx)|*.pmx";
            if(dlg.ShowDialog(this) == DialogResult.OK){
                Global.filePath = dlg.FileName;
                
                //平行移動量
                Global.offset = new Position(250, 750, 500);

                //拡大倍率
                Global.scale = 35;
                
                //PMXファイル読み取り
                reader.reader();

                //テクスチャデータの格納
                for (int i = 0; i < reader.materials.Length; i++)
                {
                    if (reader.materials[i].texture == null)
                        continue;


                    reader.materials[i].texData =
                        reader.materials[i].texture.LockBits(
                            new Rectangle(
                                0,
                                0,
                                reader.materials[i].texture.Width,
                                reader.materials[i].texture.Height),
                                ImageLockMode.ReadOnly,
                                PixelFormat.Format32bppArgb);
                }
            }
        }
    }
}