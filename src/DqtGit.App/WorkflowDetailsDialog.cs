using System.Windows.Forms;
namespace DqtGit.App {
 public partial class WorkflowDetailsDialog:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public WorkflowDetailsDialog(string title,string details){InitializeComponent();Icon=BrandAssets.AppIcon;Text=title;detailsBox.Text=details;detailsBox.Select(0,0);}
 }
}
