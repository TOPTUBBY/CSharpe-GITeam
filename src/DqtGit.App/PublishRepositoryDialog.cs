using System;
using System.Linq;
using System.Windows.Forms;
using DqtGit.Core;
namespace DqtGit.App {
 public partial class PublishRepositoryDialog:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public PublishRepositoryDialog(){InitializeComponent();Icon=BrandAssets.AppIcon;InputHints.Set(nameBox,"e.g., CANoe-Equipment-Tests");visibilityBox.SelectedIndex=0;}
  public string RepositoryName {get{return nameBox.Text.Trim();}}
  public bool IsPrivate {get{return visibilityBox.SelectedIndex!=1;}}
  public string Organization {get{return organizationRadio.Checked?(organizationBox.SelectedItem as GiteaOrganization).Login:null;}}
  public void Configure(string account,string defaultName,GiteaOrganization[] organizations,string visibility="Private"){
   accountRadio.Text="My account ("+account+")";
   nameBox.Text=defaultName;
   organizationBox.Items.AddRange(organizations.Cast<object>().ToArray());
   organizationRadio.Enabled=organizations.Length>0;
   organizationBox.Enabled=false;
   if(organizations.Length>0)organizationBox.SelectedIndex=0;
   else organizationHint.Text="No organizations with repository creation permission were found.";
   visibilityBox.SelectedIndex=visibility=="Public"?1:0;
  }
  void Visibility_Changed(object sender,EventArgs e){
   publishButton.Text=IsPrivate?"Create private repository":"Create public repository";
   visibilityHint.Text=IsPrivate?"Only accounts granted access on Gitea can view this repository.":"Anyone who can access this Gitea server may view the repository.";
  }
  public void SetOrganizationError(){organizationHint.Text="Organization permissions could not be checked. You can still publish to your account.";}
  void Owner_Changed(object sender,EventArgs e){organizationBox.Enabled=organizationRadio.Checked;}
  void Publish_Click(object sender,EventArgs e){
   if(string.IsNullOrWhiteSpace(RepositoryName)){MessageBox.Show(this,"Enter a repository name.");nameBox.Focus();return;}
   if(organizationRadio.Checked&&organizationBox.SelectedItem==null){MessageBox.Show(this,"Select an organization.");return;}
   DialogResult=DialogResult.OK;
  }
 }
}
