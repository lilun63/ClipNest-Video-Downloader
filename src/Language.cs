using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Markup;

namespace ClipNest {
    // Store notices in English and translate them when rendering. Never translate video titles or paths.
    internal static class L {
        static readonly Dictionary<string,string> Chinese=new Dictionary<string,string>();
        static readonly Dictionary<string,string> Resources=new Dictionary<string,string>();
        public static bool IsChinese {get;private set;}
        static L() {
            using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Strings.tsv"),Encoding.UTF8)) {
                string line;
                while((line=reader.ReadLine())!=null) {
                    if(String.IsNullOrWhiteSpace(line))continue;
                    var row=line.Split('\t');
                    if(row.Length!=3)throw new FormatException("Invalid translation row.");
                    Chinese.Add(row[1],row[2]);
                    if(row[0]!="-")Resources.Add(row[0],row[1]);
                }
            }
        }
        public static string T(string english) {
            string value;
            return IsChinese && english!=null && Chinese.TryGetValue(english,out value)?value:english;
        }
        public static string Notice(string text) {
            if(!IsChinese || String.IsNullOrEmpty(text))return text;
            return String.Join("   ·   ",text.Split(new[]{"   ·   "},StringSplitOptions.None)
                .Select(part=>part.StartsWith("ETA ",StringComparison.Ordinal)?"剩餘 "+part.Substring(4):T(part)));
        }
        public static void Apply(Window window,string language) {
            IsChinese=language=="zh-TW";
            window.Language=XmlLanguage.GetLanguage(IsChinese?"zh-TW":"en-US");
            foreach(var item in Resources)window.Resources[item.Key]=T(item.Value);
        }
    }
}
