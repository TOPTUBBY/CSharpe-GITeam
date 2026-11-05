using System;
using System.Linq;
using System.Windows.Forms;
using DqtGit.Core;
namespace DqtGit.App {
 public partial class PublishRepositoryDialog:Form,IThemedView {
  public ThemeProvider Theme {get{return themeProvider;}}
  public PublishRepositoryDialog(){InitializeComponent();Icon=BrandAssets.AppIcon;InputHints.Set(nameBox,"e.g., CANoe-Equipment-Tests");}
  public string RepositoryName {get{return nameBox.Text.Trim();}}
  public string Organization {get{return organizationRadio.Checked?(organizationBox.SelectedItem as GiteaOrganization).Login:null;}}
  public void Configure(string account,string defaultName,GiteaOrganization[] organizations){
   accountRadio.Text="My account ("+account+")";
   nameBox.Text=defaultName;
   organizationBox.Items.AddRange(organizations.Cast<object>().ToArray());
   organizationRadio.Enabled=organizations.Length>0;
   organizationBox.Enabled=false;
   if(organizations.Length>0)organizationBox.SelectedIndex=0;
   else organizationHint.Text="No organizations with repository creation permission were found.";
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
