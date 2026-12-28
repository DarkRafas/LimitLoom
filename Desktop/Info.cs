using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using static LimitLoom.Palette;

namespace LimitLoom;

internal sealed partial class Dashboard
{
    readonly StackPanel welcome=new(){Spacing=5,Margin=new Thickness(0,4,0,6)};
    readonly StackPanel info=new(){Spacing=6,IsVisible=false};
    static string ClientHelp => OperatingSystem.IsWindows()
        ? "Codex client missing. Reinstall the Windows package."
        : "Install the Codex CLI. See About → Support.";

    static TextBlock Paragraph(string value)
    {
        var text=Text(value,12,Muted);
        text.TextWrapping=TextWrapping.Wrap;
        text.LineHeight=17;
        return text;
    }

    void ShowInfo(string page)
    {
        general.IsVisible=help.IsVisible=false;
        info.Children.Clear();
        info.IsVisible=true;
        info.Children.Add(Palette.Action("Back",null,()=>{
            if(page=="About") Toggle(true); else ShowInfo("About");
        }));
        if(page=="About")
        {
            info.Children.Add(Text($"LimitLoom {LocalUpdates.Current}",16,White,true));
            info.Children.Add(Paragraph("Independent AI usage monitor. MIT license. No affiliation with Google, OpenAI or Anthropic."));
            foreach(var item in new[]{("Privacy","PRIVACY"),("Support","SUPPORT"),
                ("License","LICENSE"),("Third-party notices","THIRD_PARTY_NOTICES")})
                info.Children.Add(Palette.Action(item.Item1,null,()=>ShowInfo(item.Item2)));
            return;
        }
        if(page is not ("PRIVACY" or "SUPPORT" or "LICENSE" or "THIRD_PARTY_NOTICES")) return;
        try
        {
            info.Children.Add(Paragraph(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,page+".txt"))));
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException)
        {
            info.Children.Add(Paragraph("Document unavailable. Reinstall the full package."));
        }
    }
}
