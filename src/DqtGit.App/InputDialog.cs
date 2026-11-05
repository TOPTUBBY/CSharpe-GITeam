using System.Windows.Forms;
namespace DqtGit.App {
 public partial class InputDialog:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public InputDialog(){InitializeComponent();Icon=BrandAssets.AppIcon;InputHints.Set(inputBox,"e.g., the name, URL or description requested above");}
  public string Value {get{return inputBox.Text;}set{inputBox.Text=value;}}
  public string Prompt {get{return promptLabel.Text;}set{promptLabel.Text=value;}}
 }
}
