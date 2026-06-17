using Microsoft.AspNetCore.Routing.Constraints;
using System.Text.RegularExpressions;

namespace CodeRoom.Core.Extensions
{
    public static class ClearString
    {
        public static string ClearName(this  string fileName)
        {
            string nameOnly = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);
            nameOnly = nameOnly.Replace(" ", "_");
            nameOnly = Regex.Replace(nameOnly, @"[^a-zA-Z0-9_]", "");
            return nameOnly + extension;
        }
    }
}
