using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
//dotnet add package SixLabors.ImageSharp
using ImgSharp = SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

using System.Text;
using _3D_Graphics;

namespace _3D_Graphics
{
    public struct Vertex
    {
        public Position pos;
        public Position pseudoNomal;
        public Position uv;
        public float light;
        public float invZ;
        public float uOverZ;
        public float vOverZ;

        public Vertex(float x, float y, float z)
        {
            pos = new Position(x, y, z);
            pseudoNomal = new Position();
            uv = new Position();
            light = 0;
        }
    }
    public struct Position
    {
        public float X;
        public float Y;
        public float Z;

        public Position(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
    }
    public struct Face
    {
        public int[] vs;
        public int materialIndex;
        public Face(int v0, int v1, int v2)
        {
            vs = new int[]
            {
                v0,
                v1,
                v2
            };
            materialIndex = -1;
        }
    }
    public struct Material
    {
        public string name;
        public Color color;
        public Bitmap texture;  
        public BitmapData texData;  
    }

    public static class Global
    {
        public static string filePath;
        public static Position offset;      //平行移動量
        public static float scale;          //拡大倍率
    }
}

public class pmx_reader
{
    
    public Vertex[] vertices;
    public Face[] faces;
    public Material[] materials;
    public void reader()
    {
        //ファイルをオープンして読み込む
        using (var reader = new BinaryReader(new FileStream(Global.filePath, FileMode.Open)))
        {
            //ヘッダ
            var headerStr = Encoding.ASCII.GetString(reader.ReadBytes(4));
            Console.WriteLine("Header Str : " + headerStr);
            var ver = reader.ReadSingle();
            Console.WriteLine("ver : " + ver);

            var headerInfoSize = reader.ReadByte();
            Console.WriteLine("Header Info Size : " + headerInfoSize);

            //Byte列
            var encoding = reader.ReadByte() == 0 ? Encoding.Unicode : Encoding.UTF8;
            Console.WriteLine("Encoding : " + encoding);
            var AdditionalUV = reader.ReadByte();
            Console.WriteLine("Additional UV : " + AdditionalUV);
            var vertexIndexSize = reader.ReadByte();
            Console.WriteLine("Vertex Index Size : " + vertexIndexSize);
            var textureIndexSize = reader.ReadByte();
            Console.WriteLine("Texture Index Size : " + textureIndexSize);
            var matrerialIndexSize = reader.ReadByte();
            Console.WriteLine("Matrerial Index Size : " + matrerialIndexSize);
            var boneIndexSize = reader.ReadByte();
            Console.WriteLine("Bone Index Size : " + boneIndexSize);
            var morphIndexSize = reader.ReadByte();
            Console.WriteLine("Morph Index Size : " + morphIndexSize);
            var rigidBodyIndexSize = reader.ReadByte();
            Console.WriteLine("Rigid Body Index Size : " + rigidBodyIndexSize);
            
            //モデル情報
            var sizeOfModelName = reader.ReadInt32(); 
            var modelName = encoding.GetString(reader.ReadBytes(sizeOfModelName));
            Console.WriteLine("Model Name : " + modelName);
            var sizeOfEnglishModelName = reader.ReadInt32(); 
            var EnglishModelName = encoding.GetString(reader.ReadBytes(sizeOfEnglishModelName));
            Console.WriteLine("English Model Name : " + EnglishModelName);
            var sizeOfComment = reader.ReadInt32(); 
            var comment = encoding.GetString(reader.ReadBytes(sizeOfComment));
            Console.WriteLine("Comment : " + comment);
            var sizeOfEnglishComment = reader.ReadInt32(); 
            var englishComment = encoding.GetString(reader.ReadBytes(sizeOfEnglishComment));
            Console.WriteLine("Enlgish Comment : " + englishComment);

            //頂点
            var numberOfVertex = reader.ReadInt32();
            Console.WriteLine("Number Of Vertex : " + numberOfVertex);
            vertices = new Vertex[numberOfVertex];
            for(int i = 0; i < numberOfVertex; i++)
            {
                vertices[i] = new Vertex();
                vertices[i].pos.X = reader.ReadSingle();
                vertices[i].pos.Y = -reader.ReadSingle();           // MMDモデルはY軸が反転しているので反転する
                vertices[i].pos.Z = reader.ReadSingle();
                
                //疑似法線ベクトル
                vertices[i].pseudoNomal.X = reader.ReadSingle();
                vertices[i].pseudoNomal.Y = reader.ReadSingle();           // MMDモデルはY軸が反転しているので反転する
                vertices[i].pseudoNomal.Z = reader.ReadSingle();
                
                //UV
                vertices[i].uv.X = reader.ReadSingle();
                vertices[i].uv.Y = reader.ReadSingle();
                
                reader.ReadBytes(16 * AdditionalUV);    // 使用しない
                var weightTransfromType = reader.ReadByte();
                uint ReadBoneNumber(byte size) => size == 1 ? reader.ReadByte() : size == 2 ? reader.ReadUInt16() : reader.ReadUInt32();
                switch (weightTransfromType)
                {
                    case 0: //BDEF1
                        ReadBoneNumber(boneIndexSize);
                    break;
                    case 1: //BDEF2
                        for(int j = 0; j < 2; ++j) ReadBoneNumber(boneIndexSize);
                        reader.ReadSingle();
                    break;
                    case 2: //BDEF4
                        for (int j = 0; j < 4; ++j) ReadBoneNumber(boneIndexSize);
                        for (int j = 0; j < 4; ++j) reader.ReadSingle();
                    break;
                    case 3:// SDEF →非対応だがBDEF2で代用
                        for (int j = 0; j < 2; ++j) ReadBoneNumber(boneIndexSize);
                        reader.ReadSingle();
                        reader.ReadBytes(3 * 12);
                    break;
                    case 4: //QEDF
                        Console.WriteLine("QDEFは非対応");
                    break;
                }
                reader.ReadSingle();    // 使用しない
            }

            //面
            var numberOfFace = reader.ReadInt32() / 3;  //PMX仕様は面の数ではなく面を構成している頂点の数のため３で割る
            Console.WriteLine("Number Of Face : " + numberOfFace);
            faces = new Face [numberOfFace];
            for(int i = 0; i < numberOfFace; i++)
            {
                faces[i] = new Face(0, 0, 0);
                switch (vertexIndexSize)
                {
                    case 1:
                        //符号なし 8bit
                        for(int j = 0; j < 3; ++j) faces[i].vs[j] = reader.ReadByte();
                    break;
                    case 2:
                        //符号なし 16bit
                        for(int j = 0; j < 3; ++j) faces[i].vs[j] = reader.ReadUInt16();
                    break;
                    case 4:
                        //符号あり 32bit
                        for(int j = 0; j < 3; ++j) faces[i].vs[j] = reader.ReadInt32();
                    break;
                }
            }
            
            //テクスチャ
            var numberofTexture = reader.ReadInt32();
            Console.WriteLine("Number of Texture : " + numberofTexture);
            var texturePaths = new string[numberofTexture];
            for(int i = 0; i < numberofTexture; i++)
            {
                var sizeOfTexturePath = reader.ReadInt32();
                texturePaths[i] = encoding.GetString(reader.ReadBytes(sizeOfTexturePath));
            }

            //材質
            var numberOfMaterial = reader.ReadInt32();
            Console.WriteLine("Number Of Material : " + numberOfMaterial);
            materials = new Material[numberOfMaterial];
            int faceIndex = 0;
            for(int i = 0; i < numberOfMaterial; i++)
            {
                materials[i] = new Material();
                var sizeOfMaterialName = reader.ReadInt32();
                materials[i].name = encoding.GetString(reader.ReadBytes(sizeOfMaterialName));
                var sizeOfEnglishMaterialName = reader.ReadInt32();
                encoding.GetString(reader.ReadBytes(sizeOfEnglishMaterialName));
                var rgba = new int[4];
                for(int j = 0; j < 4; j++) rgba[j] = (int)(255 * reader.ReadSingle());
                materials[i].color = Color.FromArgb(rgba[3], rgba[0], rgba[1], rgba[2]);
                reader.ReadBytes(12 + 4 + 12 + 1 + 16 + 4);
                int textureIndex = 0;
                switch (textureIndexSize)
                {
                    case 1:
                        textureIndex = reader.ReadSByte();  //符号あり 8bit
                    break;
                    case 2:
                        textureIndex = reader.ReadInt16();  //符号あり 16bit
                    break;
                    case 4:
                        textureIndex = reader.ReadInt32();  //符号あり 32bit
                    break;
                }

                string modelDir = Path.GetDirectoryName(Global.filePath)!;
                if(textureIndex == -1)
                {
                    materials[i].texture = null;
                }else{
                    string texPath = Path.GetFullPath(
                        Path.Combine(modelDir, texturePaths[textureIndex])
                    );
                    materials[i].texture = LoadTexture(texPath);
                }

                reader.ReadBytes(textureIndexSize + 1);
                var commonToonFlag = reader.ReadByte();
                if(commonToonFlag == 0) reader.ReadBytes(textureIndexSize);
                else reader.ReadByte();
                var sizeOfMemo = reader.ReadInt32();
                reader.ReadBytes(sizeOfMemo);
                var n = reader.ReadInt32() / 3; //材質に対応する面の数
                for(int j = 0; j < n; j++)
                {
                    faces[faceIndex].materialIndex = i;
                    faceIndex++;
                }        
            }
        }
    }

    //TGA読み取り対応関数
    public static Bitmap LoadTexture(string path)
    {
        //拡張子取得
        string ext = Path.GetExtension(path).ToLower();

        if(ext == ".tga")
        {
            using(var img = ImgSharp.Image.Load<Rgba32>(path))
            {
                Bitmap bmp = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);

                for(int y = 0; y < img.Height; y++){
                    for(int x = 0; x < img.Width; x++){
                        Rgba32 p = img[x, y];

                        bmp.SetPixel(
                            x, y,
                            System.Drawing.Color.FromArgb(
                                p.A,
                                p.R,
                                p.G,
                                p.B
                            )
                        );
                    }
                }
                return bmp;
            }
        } else{
            return new Bitmap(path);
        }
    }
}

