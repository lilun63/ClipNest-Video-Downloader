using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class IconWriter {
    [STAThread] static void Main() {
        var sizes=new[]{16,24,32,48,64,128,256};
        using (var file=File.Create("build/ClipNest.ico"))
        using (var output=new BinaryWriter(file)) {
            output.Write((ushort)0); output.Write((ushort)1); output.Write((ushort)sizes.Length);
            int offset=6+16*sizes.Length;
            foreach(var size in sizes) {
                Image element;
                using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("icons.app"))
                    element=new Image {Source=BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad)};
                RenderOptions.SetBitmapScalingMode(element,BitmapScalingMode.HighQuality);
                element.Measure(new Size(size,size));
                element.Arrange(new Rect(0,0,size,size));
                element.UpdateLayout();
                var image=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);
                image.Render(element);
                var png=new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(image));
                using(var data=new MemoryStream()) {
                    png.Save(data);
                    output.Write((byte)size); output.Write((byte)size);
                    output.Write((ushort)0); output.Write((ushort)1); output.Write((ushort)32);
                    output.Write((int)data.Length); output.Write(offset);
                    long position=file.Position;
                    file.Position=offset;
                    output.Write(data.ToArray());
                    offset+=(int)data.Length;
                    file.Position=position;
                }
            }
        }
    }
}
