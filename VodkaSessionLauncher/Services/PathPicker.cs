using Microsoft.Win32;

namespace VodkaSessionLauncher.Services;

public sealed class PathPicker
{
    public string? PickVodkaExecutable()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Sélectionner Vodka.exe",
            Filter = "Vodka.exe|Vodka.exe|Tous les fichiers|*.*"
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickOpenVpnExecutable()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Sélectionner openvpn.exe",
            Filter = "openvpn.exe|openvpn.exe|Tous les fichiers|*.*"
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickFolder(string title)
    {
        var dialog = new OpenFolderDialog
        {
            Title = title
        };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public string? PickSaveFile(string suggestedName)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Exporter le journal",
            FileName = suggestedName,
            Filter = "Journal texte|*.txt"
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
