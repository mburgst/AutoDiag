using Avalonia.Controls;
namespace AutoDiag.Desktop;
public partial class MainWindow:Window
{
    public MainWindow(){InitializeComponent();DataContext=new MainViewModel();}
}
