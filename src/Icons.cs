using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ClipNest {
    internal static class Icons {
        public static void Load(Window window) {
            var asm=Assembly.GetExecutingAssembly();
            foreach(string resource in asm.GetManifestResourceNames()) {
                if(!resource.StartsWith("icons."))continue;
                using(var stream=asm.GetManifestResourceStream(resource)) {
                    var image=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    image.Freeze();
                    window.Resources[resource]=image;
                }
            }
            window.Icon=(ImageSource)window.FindResource("icons.app");
        }
        public static Image Get(Window window,string name,double size) {
            var img=new Image{Source=(ImageSource)window.FindResource("icons."+name),Height=size,Width=size,Stretch=Stretch.Uniform,
                VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
            return img;
        }
    }
}
