using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ClipNest {
    internal static class FolderPicker {
        [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
        class FileOpenDialog {}
        [ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem {
            void BindToHandler(); void GetParent();
            void GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        }
        [ComImport,Guid("42f85136-db7e-439c-85f1-e4075d135fc8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileDialog {
            [PreserveSig] int Show(IntPtr owner);
            void SetFileTypes(); void SetFileTypeIndex(); void GetFileTypeIndex(); void Advise(); void Unadvise();
            void SetOptions(uint options); void GetOptions(out uint options);
            void SetDefaultFolder(); void SetFolder(IShellItem item); void GetFolder(); void GetCurrentSelection();
            void SetFileName(); void GetFileName(); void SetTitle([MarshalAs(UnmanagedType.LPWStr)]string title);
            void SetOkButtonLabel(); void SetFileNameLabel(); void GetResult(out IShellItem item);
        }
        [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,PreserveSig=false)]
        static extern void SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,out IShellItem result);
        public static string Pick(Window owner, string path) {
            var dialog=(IFileDialog)new FileOpenDialog();
            IShellItem start=null, selected=null;
            try {
                uint flags; dialog.GetOptions(out flags);
                dialog.SetOptions(flags|0x20|0x40|0x02000000);
                dialog.SetTitle(L.T("Choose folder"));
                if(Directory.Exists(path)) {
                    Guid id=typeof(IShellItem).GUID;
                    SHCreateItemFromParsingName(path,IntPtr.Zero,ref id,out start);
                    dialog.SetFolder(start);
                }
                int result=dialog.Show(new WindowInteropHelper(owner).Handle);
                if(result==unchecked((int)0x800704C7)) return null;
                Marshal.ThrowExceptionForHR(result);
                dialog.GetResult(out selected);
                string output; selected.GetDisplayName(0x80058000,out output);
                return output;
            } finally {
                if(start!=null) Marshal.ReleaseComObject(start);
                if(selected!=null) Marshal.ReleaseComObject(selected);
                Marshal.ReleaseComObject(dialog);
            }
        }
    }
}
