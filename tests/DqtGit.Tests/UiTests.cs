using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DqtGit.App;
namespace DqtGit.Tests {
 internal static class UiTests {
  public static void Run(){
   Program.Test("existing GitHub repositories can configure a masked session credential",()=>{
    using(var dialog=new GitHubCredentialDialog()){
     var token=dialog.Controls.Find("tokenBox",true);
     Program.True(token.Length==1&&((TextBox)token[0]).UseSystemPasswordChar,"GitHub token must be masked");
     Program.True(Array.IndexOf(ActionDialog.Operations,"Set GitHub credentials")>=0,"Existing repository has no credential action");
     Program.True(Array.IndexOf(ActionDialog.Operations,"Clear GitHub credentials")>=0,"Credential cannot be cleared from session");
     Program.True(CloneRepositoryDialog.IsGitHubUrl("https://github.com/team/repo.git"),"GitHub URL rejected");
     Program.True(!CloneRepositoryDialog.IsGitHubUrl("https://github.com.evil.invalid/team/repo.git"),"Credentials might leak to another host");
     var guidance=typeof(MainForm).GetMethod("ErrorGuidance",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
     Program.True(((string)guidance.Invoke(null,new object[]{new InvalidOperationException("remote: Invalid username or token; Authentication failed for 'https://github.com/team/repo.git'")})).Contains("Set GitHub credentials"),"Failed Push does not explain how to update GitHub token");
    }
   });
   Program.Test("history switches between list and Git graph without losing commit selection",()=>{using(var form=new MainForm()){
    var views=(TabControl)form.Controls.Find("historyViews",true)[0];var list=(ListBox)form.Controls.Find("historyList",true)[0];
    var remote=(CheckBox)form.Controls.Find("historyRemote",true)[0];
    var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
    var current=new DqtGit.Core.CommitInfo{Sha=new string('a',40),Subject="current",Parents=new string[0]};
    var alternate=new DqtGit.Core.CommitInfo{Sha=new string('c',40),Subject="alternate",Parents=new string[0]};
    var branch=new DqtGit.Core.CommitInfo{Sha=new string('b',40),Subject="branch merge",Parents=new[]{current.Sha,alternate.Sha},Labels=new[]{"feature"}};
    typeof(MainForm).GetField("history",flags).SetValue(form,new System.Collections.Generic.List<DqtGit.Core.CommitInfo>{current});
    typeof(MainForm).GetField("graphHistory",flags).SetValue(form,new System.Collections.Generic.List<DqtGit.Core.CommitInfo>{branch,current,alternate});
    typeof(MainForm).GetMethod("RenderHistory",flags).Invoke(form,null);Program.Equal(1,list.Items.Count);
    Program.Equal(2,views.TabPages.Count);Program.True(remote.Checked,"Remote branches should be available initially");
    Program.Equal(DrawMode.Normal,list.DrawMode);
    form.CreateControl();views.CreateControl();views.SelectedIndex=1;
    var switchView=typeof(MainForm).GetMethod("HistoryView_Changed",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    switchView.Invoke(form,new object[]{views,EventArgs.Empty});Program.Equal(DrawMode.OwnerDrawFixed,list.DrawMode);
    Program.Equal(3,list.Items.Count);Program.True(list.Items[0]==branch,"Graph does not include the other branch");
    var allLanes=(CheckBox)form.Controls.Find("historyGraphAllLanes",true)[0];
    Program.True(!allLanes.Checked&&!list.HorizontalScrollbar,"Git graph must start in compact view");
    allLanes.Checked=true;Program.True(list.HorizontalScrollbar,"Full graph must allow horizontal scrolling");
    allLanes.Checked=false;Program.True(!list.HorizontalScrollbar,"Compact graph must restore readable titles");
    var rows=(System.Collections.IList)typeof(MainForm).GetField("graphRows",flags).GetValue(form);
    var nodeColor=rows[0].GetType().GetField("NodeColor");
    Program.Equal(nodeColor.GetValue(rows[0]),nodeColor.GetValue(rows[1]));
    Program.True(!Equals(nodeColor.GetValue(rows[0]),nodeColor.GetValue(rows[2])),"Merge branches should have distinct, stable lane colors");
    using(var bitmap=new Bitmap(480,120))using(var graphics=Graphics.FromImage(bitmap)){
     var draw=typeof(MainForm).GetMethod("HistoryGraph_DrawItem",flags);
     for(int i=0;i<3;i++)draw.Invoke(form,new object[]{list,new DrawItemEventArgs(graphics,list.Font,new Rectangle(0,i*40,480,40),i,DrawItemState.None,Color.Black,Color.White)});
     Program.Equal(bitmap.GetPixel(12,39),bitmap.GetPixel(12,40));
     Program.True(bitmap.GetPixel(12,39).ToArgb()!=Color.White.ToArgb(),"Graph branch lines are disconnected between commits");
    }
    Program.True(list.Parent==views.TabPages[1],"Graph must contain the same commit list used by History details");
    views.SelectedIndex=0;switchView.Invoke(form,new object[]{views,EventArgs.Empty});Program.Equal(DrawMode.Normal,list.DrawMode);
    Program.Equal(1,list.Items.Count);
    Program.True(list.Parent==views.TabPages[0],"Commit list was not restored");
   }});
   Program.Test("PR and release controls expose details review and publication without scrolling",()=>{using(var form=new MainForm()){
    var pulls=(FlowLayoutPanel)form.Controls.Find("pullsToolbar",true)[0];var releases=(FlowLayoutPanel)form.Controls.Find("releasesToolbar",true)[0];
    Program.True(pulls.WrapContents&&!pulls.AutoScroll&&releases.WrapContents&&!releases.AutoScroll,"Workflow controls should wrap at narrow widths");
    var resize=typeof(MainForm).GetMethod("WorkflowToolbar_Resize",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    pulls.Width=620;resize.Invoke(form,new object[]{pulls,EventArgs.Empty});Program.True(pulls.Height>48,"PR controls must gain a second row when narrow");
    releases.Width=500;resize.Invoke(form,new object[]{releases,EventArgs.Empty});Program.True(releases.Height>48,"Release controls must gain a second row when narrow");
    foreach(string name in new[]{"pullDetailsButton","reviewPullButton","releaseAssetsButton","publishReleaseButton"})Program.True(form.Controls.Find(name,true).Length==1,"Missing workflow control: "+name);
    Program.True(ActionDialog.Operations.Contains("Apply stash with staged state")&&ActionDialog.Operations.Contains("Delete remote tag")&&ActionDialog.Operations.Contains("Track LFS pattern"),"Advanced Git actions are missing");
    using(var detail=new WorkflowDetailsDialog("Preview","example")){
     Program.Equal(form.Icon.Handle,detail.Icon.Handle);
     Program.True(((TextBox)detail.Controls.Find("detailsBox",true)[0]).ReadOnly,"Details must not edit repository data");
     detail.Theme.Apply(detail,"Dark",null);
    }
   }});
   Program.Test("brand uses matching Light and Dark artwork and embeds the application icon",()=>{using(var form=new MainForm()){
    var mark=(PictureBox)form.Controls.Find("brandSymbol",true)[0];
    var wordmark=(PictureBox)form.Controls.Find("brandWordmark",true)[0];
    var header=(TableLayoutPanel)form.Controls.Find("header",true)[0];
    var tagline=(Label)form.Controls.Find("brandTagline",true)[0];
    Program.True(mark.Image!=null&&wordmark.Image!=null&&form.Icon!=null,"Brand artwork or window icon is missing");
    Program.Equal("Engineering Git workflows for Windows and Gitea",tagline.Text);
    Program.True(header.Height>=56&&mark.SizeMode==PictureBoxSizeMode.Zoom&&wordmark.SizeMode==PictureBoxSizeMode.Zoom,"Brand must scale inside the header");
    var change=typeof(MainForm).GetMethod("ApplyBranding",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    change.Invoke(form,new object[]{"Light"});var light=mark.Image;
    change.Invoke(form,new object[]{"Dark"});
    Program.True(mark.Image!=light&&wordmark.Image!=null,"Dark logo did not replace Light logo");
    change.Invoke(form,new object[]{"Light"});Program.True(mark.Image==light,"Light logo was not restored");
    using(var embedded=Icon.ExtractAssociatedIcon(typeof(MainForm).Assembly.Location))using(var bitmap=embedded.ToBitmap()){
     Program.True(bitmap.GetPixel(bitmap.Width/2,bitmap.Height/2).A>0,"EXE icon was not embedded");
    }
   }});
   Program.Test("login suggests saved usernames below the field without appending text",()=>{using(var login=new LoginForm()){
    var names=(ComboBox)login.Controls.Find("usernameBox",true)[0];var http=(CheckBox)login.Controls.Find("httpCheck",true)[0];
    Program.Equal(AutoCompleteMode.Suggest,names.AutoCompleteMode);Program.True(http.Checked,"HTTP choice should start checked for the LAN server");
    login.SetRememberedUsers(new[]{new DqtGit.Core.RememberedGiteaUser{ServerUrl="https://git.example.invalid/team/",Username="engineer"},new DqtGit.Core.RememberedGiteaUser{ServerUrl="https://other.example.invalid/",Username="other"}});
    login.ServerUrl="https://git.example.invalid/team/";names.Text="eng";
    Program.Equal("eng",names.Text);Program.Equal(1,names.Items.Count);Program.Equal("engineer",names.Items[0].ToString());
    login.ServerUrl="https://other.example.invalid/";Program.Equal("eng",names.Text);Program.Equal("other",names.Items[0].ToString());
    login.ServerUrl="invalid";Program.Equal(0,names.Items.Count);
   }});
   Program.Test("restored Gitea sign-in displays the same sign-out label as a fresh session",()=>{
    string root=System.IO.Path.Combine(Environment.CurrentDirectory,"output","ui-session-tests",Guid.NewGuid().ToString("N"));
    var settings=new DqtGit.Core.SettingsStore(root);settings.Save(new DqtGit.Core.AppSettings());
    new DqtGit.Core.CredentialStore(root).Save(new DqtGit.Core.SessionCredential{ServerUrl="https://git.example.invalid/",Username="engineer",Secret="synthetic-test-token",IsToken=true});
    using(var form=new MainForm()){
     form.InitializeSession(settings);
     Program.Equal("engineer / Sign out",((Button)form.Controls.Find("accountButton",true)[0]).Text);
     Program.Equal("engineer",settings.Load().RememberedGiteaUsers[0].Username);
    }
   });
   Program.Test("partial patch adjusts later hunk after skipping an earlier insertion",()=>{
    string header="diff --git a/example.txt b/example.txt\n--- a/example.txt\n+++ b/example.txt\n";
    string[] hunks={"@@ -1,0 +2,1 @@\n+added\n","@@ -5,1 +6,1 @@\n-old\n+new\n"};
    string patch=PatchLineSelection.Build(header,hunks,new[]{false,true},new[]{new[]{true},new[]{true,true}});
    Program.True(!patch.Contains("+added")&&patch.Contains("@@ -5,1 +5,1 @@"),"Skipping an earlier hunk must adjust later new-line numbers");
   });
   Program.Test("partial commit dialog lets users uncheck individual changed lines",()=>{using(var dialog=new PatchForm()){
    dialog.SetPatch("diff --git a/sample.txt b/sample.txt\n--- a/sample.txt\n+++ b/sample.txt\n@@ -1,3 +1,3 @@\n-first\n+FIRST\n second\n-third\n+THIRD\n");
    var lines=(CheckedListBox)dialog.Controls.Find("lineList",true)[0];
    Program.Equal(4,lines.Items.Count);
    lines.SetItemChecked(2,false);lines.SetItemChecked(3,false);
    Program.True(dialog.SelectedPatch.Contains("+FIRST")&&!dialog.SelectedPatch.Contains("+THIRD"),"Unchecked line still appears in selected patch");
    Program.True(dialog.SelectedPatch.Contains(" third"),"Unchecked removal should remain context");
   }});
   Program.Test("conflict guide shows both stages and requires a deliberate action",()=>{
    var preview=new DqtGit.Core.ConflictPreview{Path="src/example.txt",State="UU",Ours="current branch",Theirs="incoming branch",Working="<<<<<<< HEAD",HasOurs=true,HasTheirs=true};
    using(var dialog=new ConflictDialog(preview,"rebase")){
     Program.True(((TextBox)dialog.Controls.Find("oursBox",true)[0]).Text.Contains("current branch"),"Ours preview is missing");
     Program.True(((TextBox)dialog.Controls.Find("theirsBox",true)[0]).Text.Contains("incoming branch"),"Theirs preview is missing");
     Program.True(((Label)dialog.Controls.Find("guideLabel",true)[0]).Text.Contains("upstream"),"Rebase side meanings are missing");
     Program.Equal<string>(null,dialog.Choice);
     Program.True(dialog.Controls.Find("stageButton",true)[0].Enabled,"Mark resolved must remain an explicit choice");
     dialog.Theme.Apply(dialog,"Dark",null);
     Program.True(dialog.Controls.Find("workingBox",true)[0].BackColor.GetBrightness()<0.3,"Preview should follow dark theme");
    }
    preview.HasOurs=false;
    using(var dialog=new ConflictDialog(preview,"merge"))Program.True(!dialog.Controls.Find("oursButton",true)[0].Enabled,"Missing index stage cannot be selected");
   });
   Program.Test("commit action counts checked files and toolbar wraps without scrolling",()=>{using(var form=new MainForm()){
    var format=typeof(MainForm).GetMethod("CommitActionText",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
    Program.Equal("Commit 2 files to master",(string)format.Invoke(null,new object[]{2,"master"}));
    Program.Equal("Commit 1 file to develop",(string)format.Invoke(null,new object[]{1,"develop"}));
    var toolbar=(FlowLayoutPanel)form.Controls.Find("toolbar",true)[0];
    var branch=(ComboBox)form.Controls.Find("branchBox",true)[0];
    var repo=(ComboBox)form.Controls.Find("repositoryPicker",true)[0];
    Program.True(!toolbar.AutoScroll&&toolbar.WrapContents,"Top controls should wrap rather than scroll");
    Program.Equal(branch.Font.Size,repo.Font.Size);
    form.Width=780;typeof(MainForm).GetMethod("Toolbar_Resize",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(form,new object[]{toolbar,EventArgs.Empty});
    Program.True(toolbar.Height>52,"Narrow toolbar must allow more than one row");
    Program.True(form.Controls.Find("hideWhitespaceCheck",true).Length==1&&form.Controls.Find("moreContextCheck",true).Length==1,"Diff display options missing");
   }});
   Program.Test("preview cannot start automatic replacement before crash recovery is accepted",()=>{using(var form=new UpdateForm()){form.SetUpdate(new DqtGit.Core.UpdateManifest{Version="1.1.0",PackageUrl="https://updates.example.invalid/app.zip",Size=1});Program.True(!form.Controls.Find("updateButton",true)[0].Enabled,"Unsafe preview installer remains enabled");}});
   Program.Test("all owned forms construct without server or configuration and share the GITeam icon",()=>{using(var main=new MainForm()){
    foreach(Type type in new[]{typeof(MainForm),typeof(InputDialog),typeof(LoginForm),typeof(SettingsForm),typeof(RepositoryDialog),typeof(CreateRepositoryDialog),typeof(CloneRepositoryDialog),typeof(PublishRepositoryDialog),typeof(ActionDialog),typeof(UpdateForm),typeof(PatchForm)})using(var form=(Form)Activator.CreateInstance(type)){
     Program.True(form.Controls.Count>0,"Empty designer surface: "+type.Name);
     Program.Equal(main.Icon.Handle,form.Icon.Handle);
    }
   }});
   Program.Test("publish owner selection keeps unauthorized organizations unavailable",()=>{using(var dialog=new PublishRepositoryDialog()){
    dialog.Configure("engineer","my-project",new DqtGit.Core.GiteaOrganization[0]);
    Program.True(!dialog.Controls.Find("organizationRadio",true)[0].Enabled,"Cannot create in an unavailable organization");
    Program.Equal("my-project",dialog.RepositoryName);
    Program.True(dialog.IsPrivate,"Publish should default to Private");
    dialog.Configure("engineer","my-project",new DqtGit.Core.GiteaOrganization[0],"Public");
    Program.True(!dialog.IsPrivate,"Create visibility should carry into Publish");
    Program.True(dialog.Controls.Find("publishButton",true)[0].Text.Contains("public"),"Publish action must reflect visibility");
   }});
   Program.Test("theme respects designer color override and never moves controls",()=>{using(var form=new Form())using(var themed=new Panel())using(var manual=new Button()){form.Controls.Add(themed);form.Controls.Add(manual);manual.BackColor=Color.Magenta;manual.ForeColor=Color.Yellow;manual.Location=new Point(31,47);manual.Size=new Size(123,41);var provider=new ThemeProvider();provider.SetUseThemeColors(manual,false);provider.Apply(form,"Dark",null);Program.Equal(Color.Magenta,manual.BackColor);Program.Equal(Color.Yellow,manual.ForeColor);Program.Equal(new Point(31,47),manual.Location);Program.Equal(new Size(123,41),manual.Size);Program.True(themed.BackColor.GetBrightness()<0.3,"Dark theme not applied");provider.Apply(form,"Light",null);Program.True(themed.BackColor.GetBrightness()>0.8,"Light theme not applied");Program.Equal(Color.Magenta,manual.BackColor);}});
   Program.Test("main form design-time constructor needs no Git or network",()=>{using(var form=new MainForm()){Program.True(form.Controls.Count>0,"Designer did not create a usable form");}});
   Program.Test("add dialog contains only existing repository path",()=>{using(var form=new RepositoryDialog()){Program.True(form.Controls.Find("pathBox",true).Length==1&&form.Controls.Find("modeBox",true).Length==0&&form.Controls.Find("urlBox",true).Length==0,"Add dialog still mixes unrelated operations");}});
   Program.Test("create and clone dialogs keep task-specific fields",()=>{using(var create=new CreateRepositoryDialog())using(var clone=new CloneRepositoryDialog()){
    Program.True(create.Controls.Find("nameBox",true).Length==1&&create.Controls.Find("readmeCheck",true).Length==1&&create.Controls.Find("ignoreBox",true).Length==1&&create.Controls.Find("licenseBox",true).Length==1&&create.Controls.Find("urlBox",true).Length==0,"Create dialog fields are incorrect");
    var visibility=(ComboBox)create.Controls.Find("visibilityBox",true)[0];
    Program.Equal("Private",create.Options.Visibility);visibility.SelectedItem="Public";Program.Equal("Public",create.Options.Visibility);
    Program.Equal(DqtGit.Core.RepositoryTemplates.Licenses.Length,((ComboBox)create.Controls.Find("licenseBox",true)[0]).Items.Count);
    Program.Equal(DqtGit.Core.RepositoryTemplates.Ignores.Length,((ComboBox)create.Controls.Find("ignoreBox",true)[0]).Items.Count);
    Program.True(clone.Controls.Find("urlBox",true).Length==1&&clone.Controls.Find("pathBox",true).Length==1&&clone.Controls.Find("nameBox",true).Length==0,"Clone dialog fields are incorrect");
    Program.Equal("Project",CloneRepositoryDialog.RemoteFolderName("https://git.example.invalid/team/Project.git"));
    Program.Equal("Project",CloneRepositoryDialog.RemoteFolderName("git@git.example.invalid:team/Project.git"));
    Program.Throws(()=>CloneRepositoryDialog.RemoteFolderName("https://git.example.invalid/team/../"));
   }});
   Program.Test("offline license and ignore templates are complete and have safe selections",()=>{
    foreach(string name in DqtGit.Core.RepositoryTemplates.Licenses.Skip(1)){
     var body=DqtGit.Core.RepositoryTemplates.LicenseText(name,2026,"Synthetic Tester");
     Program.True(body.Length>500&&!body.StartsWith("---"),"License text missing: "+name);
     Program.True(!body.Contains("[fullname]")&&!body.Contains("[year]"),"Copyright placeholder remains in "+name);
    }
    foreach(string name in DqtGit.Core.RepositoryTemplates.Ignores.Skip(1))Program.True(!string.IsNullOrWhiteSpace(DqtGit.Core.RepositoryTemplates.IgnoreText(name)),"Ignore template missing: "+name);
    Program.True(DqtGit.Core.RepositoryTemplates.IgnoreText("C# / .NET").Contains("obj/"),".NET outputs must be ignored");
    Program.True(DqtGit.Core.RepositoryTemplates.IgnoreText("Python").Contains("__pycache__/"),"Python caches must be ignored");
    Program.Throws(()=>DqtGit.Core.RepositoryTemplates.LicenseText("Unknown",2026,"Synthetic Tester"));
    Program.Throws(()=>DqtGit.Core.RepositoryTemplates.IgnoreText("Unknown"));
   });
   Program.Test("GitHub clone credentials are explicit, masked, and scoped to GitHub HTTPS",()=>{using(var clone=new CloneRepositoryDialog()){
    var url=(TextBox)clone.Controls.Find("urlBox",true)[0];
    var user=(TextBox)clone.Controls.Find("githubUserBox",true)[0];
    var token=(TextBox)clone.Controls.Find("githubTokenBox",true)[0];
    Program.True(token.UseSystemPasswordChar,"GitHub token must be masked");
    Program.True(CloneRepositoryDialog.IsGitHubUrl("https://github.com/team/private.git"),"GitHub HTTPS should accept a token");
    Program.True(!CloneRepositoryDialog.IsGitHubUrl("https://github.com.evil.invalid/team/private.git")&&!CloneRepositoryDialog.IsGitHubUrl("http://github.com/team/private.git"),"Tokens must be restricted to GitHub HTTPS");
    url.Text="https://github.com/team/private.git";user.Text="engineer";token.Text="sample-secret";
    Program.Equal("engineer",clone.GitHubUsername);Program.Equal("sample-secret",clone.GitHubToken);
    url.Text="https://gitea.example.invalid/team/private.git";
    Program.Equal("",clone.GitHubUsername);Program.Equal("",clone.GitHubToken);
    Program.Equal("",token.Text);
   }});
   Program.Test("clone GitHub fields fit the tab and have distinct labels and empty input hints",()=>{using(var clone=new CloneRepositoryDialog()){
    clone.Show();clone.Width=510;
    var tab=(TabPage)clone.Controls.Find("urlTab",true)[0];
    var url=(TextBox)clone.Controls.Find("urlBox",true)[0];url.Text="https://github.com/team/private.git";
    var user=(TextBox)clone.Controls.Find("githubUserBox",true)[0];
    var token=(TextBox)clone.Controls.Find("githubTokenBox",true)[0];
    foreach(Control field in new Control[]{url,user,token,clone.Controls.Find("githubHint",true)[0]})
     Program.True(field.Right<=tab.ClientSize.Width-8,"GitHub control exceeds tab bounds: "+field.Name);
    Program.True(clone.Controls.Find("githubUserLabel",true)[0].Visible&&clone.Controls.Find("githubTokenLabel",true)[0].Visible,"Credentials must have individual labels");
    Program.True(user.AccessibleDescription.Contains("your-github-username")&&token.AccessibleDescription.Contains("personal access token"),"Example hints are missing");
    Program.Equal("",user.Text);Program.Equal("",token.Text);
    var userHint=user.Controls.OfType<Label>().Single();
    Program.True(userHint.Visible,"Empty username should display its example");
    user.Text="engineer";Program.True(!userHint.Visible,"The hint must disappear when a value is entered");user.Clear();
    clone.Theme.Apply(clone,"Dark",null);
    Program.True(userHint.ForeColor!=user.ForeColor,"Hint must stay muted in Dark theme");
    clone.Close();
   }});
   Program.Test("Gitea clone tab exposes Refresh and loads repositories on first open",()=>{using(var clone=new CloneRepositoryDialog()){
    clone.Show();clone.Width=510;
    var tab=(TabControl)clone.Controls.Find("sourceTabs",true)[0];
    var gitea=(TabPage)clone.Controls.Find("giteaTab",true)[0];
    var refresh=(Button)clone.Controls.Find("loadButton",true)[0];
    var filter=(TextBox)clone.Controls.Find("filterBox",true)[0];
    var list=(ListBox)clone.Controls.Find("remoteList",true)[0];
    var status=(Label)clone.Controls.Find("giteaLabel",true)[0];
    int calls=0;
    clone.LoadRepositories=()=>{calls++;return System.Threading.Tasks.Task.FromResult(new[]{new DqtGit.Core.GiteaRepository{full_name="lab/CANoe-Test",clone_url="https://gitea.example.invalid/lab/CANoe-Test.git"},new DqtGit.Core.GiteaRepository{full_name="engineer/Scripts"}});};
    tab.SelectedTab=gitea;Application.DoEvents();
    Program.Equal(1,calls);Program.Equal(2,list.Items.Count);
    Program.True(refresh.Visible&&filter.Right+8<=refresh.Left&&refresh.Right<=gitea.ClientSize.Width-8,"Gitea search hides Refresh");
    filter.Text="CANoe";Program.Equal(1,list.Items.Count);
    Program.True(status.Text.Contains("1 of 2"),"Search result count is missing");
    filter.Text="not-found";Program.True(status.Text.Contains("No repositories match"),"Empty search needs guidance");
    refresh.PerformClick();Program.Equal(2,calls);
    clone.Close();
   }});
   Program.Test("text entry hints provide examples without changing submitted values",()=>{using(var create=new CreateRepositoryDialog())using(var add=new RepositoryDialog())using(var main=new MainForm()){
    foreach(var box in new[]{(TextBox)create.Controls.Find("nameBox",true)[0],(TextBox)add.Controls.Find("pathBox",true)[0],(TextBox)main.Controls.Find("summaryBox",true)[0]}){
     Program.True(box.AccessibleDescription.Contains("e.g."),"Missing example: "+box.Name);
     Program.Equal("",box.Text);
    }
    var description=(TextBox)main.Controls.Find("descriptionBox",true)[0];
    Program.True(description.Controls.OfType<Label>().Any(),"Multiline example is missing");
    Program.Equal("",description.Text);
   }});
   Program.Test("Gitea sign-in cannot supply credentials to GitHub remote",()=>{using(var form=new MainForm()){
    var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
    typeof(MainForm).GetField("credential",flags).SetValue(form,new DqtGit.Core.SessionCredential{ServerUrl="https://gitea.example.invalid/",Username="engineer",Secret="gitea-only-secret",IsToken=true});
    var broker=typeof(MainForm).GetMethod("CreateBroker",flags).Invoke(form,new object[]{"https://github.com/team/private.git"});
    Program.True(broker==null,"A Gitea credential was offered to GitHub");
    var guide=typeof(MainForm).GetMethod("ErrorGuidance",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
    var advice=(string)guide.Invoke(null,new object[]{new Exception("fatal: could not read Username for 'https://github.com/team/private.git': terminal prompts disabled")});
    Program.True(advice.Contains("GitHub")&&advice.Contains("personal access token"),"GitHub clone failure needs a specific recovery step");
   }});
   Program.Test("network loss during fetch gives network guidance instead of authentication guidance",()=>{
    var guide=typeof(MainForm).GetMethod("ErrorGuidance",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
    string dns=(string)guide.Invoke(null,new object[]{new Exception("fatal: unable to access 'https://github.com/example/repo.git/': Could not resolve host: github.com")});
    Program.True(dns.Contains("network connection")&&dns.Contains("remote URL")&&dns.Contains("local files"),"Offline DNS failure must explain how to retry safely");
    Program.True(!dns.Contains("token")&&!dns.Contains("authentication"),"DNS failure must not be labeled a login problem");
    string timeout=(string)guide.Invoke(null,new object[]{new Exception("Failed to connect to git.example.invalid: Connection timed out")});
    Program.True(timeout.Contains("server is unreachable")&&timeout.Contains("retry"),"Connection timeout needs network recovery advice");
    string lan=(string)guide.Invoke(null,new object[]{new Exception("fatal: unable to access 'http://10.216.159.44:8008/team/project.git/': Failed to connect to 10.216.159.44:8008 after 3 ms: Could not connect to server")});
    Program.True(lan.Contains("network connection")&&lan.Contains("server availability"),"LAN Gitea outage needs network guidance");
   });
   Program.Test("tracking counts show pull and push directions without reversing Git output",()=>{
    var state=DqtGit.Core.RepositoryTracking.Parse("2\t7");
    Program.Equal(2,state.Ahead);Program.Equal(7,state.Behind);
    Program.Equal("Pull 7 / Push 2",state.Label);
    Program.Equal("Up to date",DqtGit.Core.RepositoryTracking.Parse("0\t0").Label);
    Program.Equal("No upstream",DqtGit.Core.RepositoryTracking.Parse(null).Label);
    Program.Throws(()=>DqtGit.Core.RepositoryTracking.Parse("oops"));
   });
   Program.Test("repository picker and toolbar surface tracking status",()=>{using(var form=new MainForm()){
    var picker=(ComboBox)form.Controls.Find("repositoryPicker",true)[0];
    Program.Equal(DrawMode.OwnerDrawFixed,picker.DrawMode);
    typeof(MainForm).GetMethod("UpdateActiveTracking",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(form,new object[]{DqtGit.Core.RepositoryTracking.Parse("2\t7")});
    Program.True(form.Controls.Find("pullButton",true)[0].Text.Contains("7"),"Pull count missing");
    Program.True(form.Controls.Find("pushButton",true)[0].Text.Contains("2"),"Push count missing");
   }});
   Program.Test("repository toolbar offers add create and clone actions",()=>{using(var form=new MainForm()){
    var button=form.Controls.Find("repositoryAddButton",true)[0] as Button;
    Program.True(button!=null&&button.ContextMenuStrip!=null&&button.ContextMenuStrip.Items.Count==3,"Repository menu is missing actions");
   }});
   Program.Test("repository selector expands and toolbar wraps without resizing the window",()=>{using(var form=new MainForm()){
    var picker=(ComboBox)form.Controls.Find("repositoryPicker",true)[0];
    var toolbar=(FlowLayoutPanel)form.Controls.Find("toolbar",true)[0];
    var add=(Button)form.Controls.Find("repositoryAddButton",true)[0];
    int originalWidth=form.Width;
    toolbar.Width=1280;
    typeof(MainForm).GetMethod("Toolbar_Resize",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(form,new object[]{toolbar,EventArgs.Empty});
    Program.True(picker.Width>=320,"Repository selector is still truncated at normal size");
    var choiceType=typeof(MainForm).GetNestedType("RepositoryChoice",System.Reflection.BindingFlags.NonPublic);
    var choice=Activator.CreateInstance(choiceType);choiceType.GetField("Path").SetValue(choice,@"C:\Projects\A-long-automotive-CANoe-IPB-22kW-HTOE-C1-repository-name");
    picker.Items.Add(choice);
    typeof(MainForm).GetMethod("UpdateRepositoryDropDownWidth",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(form,null);
    Program.True(picker.DropDownWidth>picker.Width,"Long repository names must expand the dropdown");
    toolbar.Width=740;
    typeof(MainForm).GetMethod("Toolbar_Resize",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(form,new object[]{toolbar,EventArgs.Empty});
    toolbar.PerformLayout();
    Program.True(picker.Width>=140&&picker.DropDownWidth>=picker.Width,"Picker clipped on a narrow window");
    Program.True(add.Top!=picker.Top||picker.Right+picker.Margin.Right<=add.Left-add.Margin.Left,"Picker overlaps Add");
    Program.Equal(originalWidth,form.Width);
   }});
   Program.Test("desktop layout separates repository controls, preview and operation progress",()=>{using(var form=new MainForm()){
    var picker=form.Controls.Find("repositoryPicker",true)[0] as ComboBox;
    var sidebar=form.Controls.Find("sidebarTabs",true)[0] as TabControl;
    var empty=form.Controls.Find("emptyState",true)[0] as TableLayoutPanel;
    Program.True(picker!=null&&sidebar!=null&&sidebar.TabPages.Count==2&&empty!=null,"Desktop layout is incomplete");
    Program.True(empty.Controls.Find("emptyExplorerButton",true).Length==1&&empty.Controls.Find("emptyGiteaButton",true).Length==1,"Clean repository actions are missing");
    var status=form.Controls.Find("statusStrip",true)[0] as StatusStrip;
    var progress=status.Items["activityProgress"] as ToolStripProgressBar;
    Program.True(progress!=null&&progress.Style==ProgressBarStyle.Marquee&&!progress.Visible,"Activity indicator must begin hidden");
    Program.True(status.Items["operationStatusLabel"]!=null,"Operation progress has no label");
    Program.True(status.Items["receiptLabel"]==null,"Result must not be tucked into the progress strip");
    Program.True(form.MinimumSize.Width<1024,"Window cannot fit a 1024 pixel wide screen");
    var buttons=form.Controls.Find("diffToolbar",true)[0] as FlowLayoutPanel;
    foreach(Control button in buttons.Controls)Program.True(button.Height>=32,"Diff action is clipped vertically: "+button.Name);
    var selection=(FlowLayoutPanel)form.Controls.Find("changeSelection",true)[0];
    var changeLayout=(TableLayoutPanel)selection.Parent;
    foreach(Control button in selection.Controls)Program.True(button.Height+button.Margin.Vertical+selection.Margin.Vertical<=changeLayout.RowStyles[1].Height,"Selection action is clipped vertically: "+button.Name);
    var panel=(TableLayoutPanel)form.Controls.Find("operationPanel",true)[0];
    Program.True(panel.Controls.Find("operationLabel",true).Length==1&&panel.Controls.Find("operationBar",true).Length==1,"Operation progress needs its own visible surface");
   }});
   Program.Test("result banner has room for Close and long path errors give a recovery step",()=>{using(var form=new MainForm()){
    var banner=(TableLayoutPanel)form.Controls.Find("resultBanner",true)[0];
    Program.True(banner.ColumnStyles[3].Width>=90,"Close action is clipped");
    Program.Equal(0F,banner.ColumnStyles[2].Width);
    var setReceipt=typeof(MainForm).GetMethod("SetReceipt",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    setReceipt.Invoke(form,new object[]{"Success","Done","details",null});
    Program.Equal(0F,banner.ColumnStyles[2].Width);
    setReceipt.Invoke(form,new object[]{"Commit","Committed","details","abc123"});
    Program.True(banner.ColumnStyles[2].Width>=140,"Push next action needs its own space");
    var guide=typeof(MainForm).GetMethod("ErrorGuidance",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
    var advice=(string)guide.Invoke(null,new object[]{new System.IO.PathTooLongException("The filename or extension is too long")});
    Program.True(advice.Contains("long")&&advice.Contains("path"),"Long path error has no actionable guidance");
   }});
   Program.Test("commit receipt guides publishing before push and History buttons fit narrow sidebar",()=>{using(var form=new MainForm()){
    var receipt=typeof(MainForm).GetMethod("SetReceipt",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    receipt.Invoke(form,new object[]{"Commit","Committed abc1234","details","abc1234"});
    var next=(Button)form.Controls.Find("resultNextButton",true)[0];
    Program.Equal("Publish to Gitea",next.Text);
    typeof(MainForm).GetField("repositoryHasOrigin",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(form,true);
    receipt.Invoke(form,new object[]{"Commit","Committed def5678","details","def5678"});
    Program.Equal("Push now",next.Text);
    var buttons=(FlowLayoutPanel)form.Controls.Find("historyButtons",true)[0];
    Program.True(buttons.Controls.Count==3&&buttons.Controls.Cast<Control>().All(x=>x.Height>=32),"History actions are clipped vertically");
    buttons.Width=220;Program.True(buttons.Height>=80,"History actions cannot wrap on a narrow sidebar");
    var advice=(string)typeof(MainForm).GetMethod("ErrorGuidance",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{new Exception("error: No such remote 'origin'")});
    Program.True(advice.Contains("Publish to Gitea")&&advice.Contains("Set origin URL"),"Missing origin has no useful resolution");
   }});
   Program.Test("split diff marks removed and added lines and keeps a result receipt",()=>{using(var form=new MainForm()){
    var setDiff=typeof(MainForm).GetMethod("SetDiff",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    setDiff.Invoke(form,new object[]{"diff --git a/a b/a\n@@ -1 +1 @@\n-old line\n+new line\n"});
    var left=form.Controls.Find("oldDiffBox",true)[0] as RichTextBox;
    var right=form.Controls.Find("newDiffBox",true)[0] as RichTextBox;
    left.Select(left.Text.IndexOf("old line",StringComparison.Ordinal),3);right.Select(right.Text.IndexOf("new line",StringComparison.Ordinal),3);
    Program.True(left.SelectionBackColor!=left.BackColor,"Removed line has no split highlight");
    Program.True(right.SelectionBackColor!=right.BackColor,"Added line has no split highlight: "+right.SelectionBackColor+" / "+right.BackColor+" at "+right.SelectionStart+" in "+right.Text);
    Program.True(left.SelectionBackColor!=right.SelectionBackColor,"Split changes have indistinguishable colors");
    var setReceipt=typeof(MainForm).GetMethod("SetReceipt",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    setReceipt.Invoke(form,new object[]{"Commit","Committed abc1234 - example","Commit details","abc1234"});
    var banner=form.Controls.Find("resultBanner",true)[0] as TableLayoutPanel;
    var message=form.Controls.Find("resultBannerLabel",true)[0] as Label;
    Program.True(banner!=null&&message.Text.Contains("abc1234")&&banner.Controls.Find("resultDetailsButton",true).Length==1,"Successful operation banner is not available");
    Program.True(form.Controls.Find("guideButton",true).Length==1,"Workflow guide is missing");
   }});
   Program.Test("completed operations replace stale receipts with a visible result",()=>{using(var form=new MainForm()){
    var work=typeof(MainForm).GetMethod("Work",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    Func<System.Threading.Tasks.Task> action=()=>System.Threading.Tasks.Task.FromResult(0);
    ((System.Threading.Tasks.Task<bool>)work.Invoke(form,new object[]{"Staging file",action,false,false})).GetAwaiter().GetResult();
    var banner=(Label)form.Controls.Find("resultBannerLabel",true)[0];
    Program.True(banner.Text.Contains("Staging file")&&banner.Text.Contains("complete"),"First operation has no success result");
    ((System.Threading.Tasks.Task<bool>)work.Invoke(form,new object[]{"Unstaging file",action,false,false})).GetAwaiter().GetResult();
    Program.True(banner.Text.Contains("Unstaging file"),"Old success result stayed visible after another operation");
   }});
   Program.Test("auto refresh waits for quiet and does not redraw unchanged file list",()=>{
    long now=DateTime.UtcNow.Ticks;
    var due=typeof(MainForm).GetMethod("AutoRefreshDue",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
    Program.True(!(bool)due.Invoke(null,new object[]{now,now-TimeSpan.FromSeconds(4).Ticks,now-TimeSpan.FromSeconds(30).Ticks}),"Watcher refresh ran during file writes");
    Program.True(!(bool)due.Invoke(null,new object[]{now,now-TimeSpan.FromSeconds(10).Ticks,now-TimeSpan.FromSeconds(10).Ticks}),"Watcher refresh ran too often");
    Program.True((bool)due.Invoke(null,new object[]{now,now-TimeSpan.FromSeconds(6).Ticks,now-TimeSpan.FromSeconds(16).Ticks}),"Watcher refresh never runs");
    var a=new[]{new DqtGit.Core.ChangedFile{Path="Config/CSV.can",State=" M"}};
    var b=new[]{new DqtGit.Core.ChangedFile{Path="Config/CSV.can",State=" M"}};
    var same=typeof(MainForm).GetMethod("SameChangedFiles",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
    Program.True((bool)same.Invoke(null,new object[]{a,b}),"Identical status redraws file list");
    b[0].State="M ";Program.True(!(bool)same.Invoke(null,new object[]{a,b}),"Status change was ignored");
    var preview=typeof(MainForm).GetMethod("ShouldReloadPreview",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
    Program.True(!(bool)preview.Invoke(null,new object[]{"Configuration/CAPL/CSV.can","Configuration/CAPL/CSV.can",false,"same","same"}),"Background refresh restarts selected diff");
    Program.True((bool)preview.Invoke(null,new object[]{"Configuration/CAPL/CSV.can","Configuration/CAPL/CSV.can",true,"same","same"}),"Manual refresh does not update diff");
   });
   Program.Test("background status refresh updates a changed selected preview only after it settles",()=>{
    string root=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"dqt-preview-"+Guid.NewGuid().ToString("N"));
    System.IO.Directory.CreateDirectory(root);
    try{
     string path=System.IO.Path.Combine(root,"CSV.can");System.IO.File.WriteAllText(path,"before");
     var stamp=typeof(MainForm).GetMethod("PreviewFingerprint",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
     var preview=typeof(MainForm).GetMethod("ShouldReloadPreview",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
     string before=(string)stamp.Invoke(null,new object[]{root,"CSV.can"});
     Program.True(!(bool)preview.Invoke(null,new object[]{"CSV.can","CSV.can",false,before,before}),"Unchanged file restarts diff");
     System.IO.File.WriteAllText(path,"after and longer");
     string after=(string)stamp.Invoke(null,new object[]{root,"CSV.can"});
     Program.True((bool)preview.Invoke(null,new object[]{"CSV.can","CSV.can",false,before,after}),"Changed selected file keeps stale diff");
     Program.True(!(bool)preview.Invoke(null,new object[]{"CSV.can","CSV.can",false,after,after}),"Unrelated change restarts diff");
    }finally{System.IO.File.Delete(System.IO.Path.Combine(root,"CSV.can"));System.IO.Directory.Delete(root);}
   });
   Program.Test("history refresh keeps selected commit and its current file diff",()=>{using(var form=new MainForm()){
    var field=typeof(MainForm).GetField("history",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    var entries=new System.Collections.Generic.List<DqtGit.Core.CommitInfo>{
     new DqtGit.Core.CommitInfo{Sha=new string('a',40),Subject="first",Author="tester"},
     new DqtGit.Core.CommitInfo{Sha=new string('b',40),Subject="second",Author="tester"}};
    field.SetValue(form,entries);
    var render=typeof(MainForm).GetMethod("RenderHistory",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    var list=(ListBox)form.Controls.Find("historyList",true)[0];
    render.Invoke(form,null);list.SelectedIndex=1;
    var detail=(RichTextBox)form.Controls.Find("historyBox",true)[0];detail.Text="diff being read";
    field.SetValue(form,new System.Collections.Generic.List<DqtGit.Core.CommitInfo>{entries[0],new DqtGit.Core.CommitInfo{Sha=entries[1].Sha,Subject=entries[1].Subject,Author="tester"}});
    render.Invoke(form,null);
    Program.Equal(entries[1].Sha,((DqtGit.Core.CommitInfo)list.SelectedItem).Sha);
    Program.Equal("diff being read",detail.Text);
   }});
   Program.Test("history shows commit metadata, files and colored patch",()=>{using(var form=new MainForm()){
    var sidebar=form.Controls.Find("sidebarHistoryTab",true)[0] as TabPage;
    var detail=form.Controls.Find("historyDetailSplit",true)[0] as SplitContainer;
    Program.True(sidebar.Controls.Find("historyList",true).Length==1&&detail.Panel1.Controls.Find("historyFilesList",true).Length==1,"History navigation or changed-file list is missing");
    var set=typeof(MainForm).GetMethod("SetHistoryContent",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    set.Invoke(form,new object[]{"commit abc\n@@ -1 +1 @@\n-old\n+new\n"});
    var box=form.Controls.Find("historyBox",true)[0] as RichTextBox;
    box.Select(box.Text.IndexOf("+new",StringComparison.Ordinal),3);
    Program.True(box.SelectionBackColor!=box.BackColor,"History patch has no added-line highlight");
   }});
   Program.Test("switching theme recolors the open history and split diff without changing selection",()=>{using(var form=new MainForm()){
    var settings=new DqtGit.Core.AppSettings{Theme="Light"};
    typeof(MainForm).GetField("settings",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(form,settings);
    var apply=typeof(MainForm).GetMethod("ApplyThemeAndRefreshPreviews",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    var setHistory=typeof(MainForm).GetMethod("SetHistoryContent",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    var setDiff=typeof(MainForm).GetMethod("SetDiff",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
    var history=(RichTextBox)form.Controls.Find("historyBox",true)[0];
    var old=(RichTextBox)form.Controls.Find("oldDiffBox",true)[0];
    var added=(RichTextBox)form.Controls.Find("newDiffBox",true)[0];
    var files=(ListBox)form.Controls.Find("historyFilesList",true)[0];
    files.Items.Add("Commit details");files.Items.Add("README.md");files.SelectedIndex=1;
    apply.Invoke(form,null);
    string patch="@@ -1 +1 @@\n-removed\n+added\n"+string.Concat(Enumerable.Repeat(" context line\n",350));
    setHistory.Invoke(form,new object[]{patch});
    setDiff.Invoke(form,new object[]{"@@ -1 +1 @@\n-removed\n+added\n"});
    history.Select(history.Text.IndexOf("+added",StringComparison.Ordinal),6);var before=history.SelectionBackColor;
    old.Select(old.Text.IndexOf("removed",StringComparison.Ordinal),7);var oldBefore=old.SelectionBackColor;
    added.Select(added.Text.IndexOf("added",StringComparison.Ordinal),5);var addedBefore=added.SelectionBackColor;
    int selection=history.SelectionStart,length=history.SelectionLength;string text=history.Text;
    history.CreateControl();history.Select(history.TextLength,0);history.ScrollToCaret();history.Select(selection,length);
    int firstVisible=history.GetCharIndexFromPosition(new Point(4,4));
    settings.Theme="Dark";apply.Invoke(form,null);
    Program.Equal(text,history.Text);Program.Equal(1,files.SelectedIndex);
    Program.Equal(selection,history.SelectionStart);Program.Equal(length,history.SelectionLength);
    Program.Equal(firstVisible,history.GetCharIndexFromPosition(new Point(4,4)));
    Program.True(history.SelectionBackColor!=before,"Open History line kept the Light background");
    old.Select(old.Text.IndexOf("removed",StringComparison.Ordinal),7);
    added.Select(added.Text.IndexOf("added",StringComparison.Ordinal),5);
    Program.True(old.SelectionBackColor!=oldBefore&&added.SelectionBackColor!=addedBefore,"Split diff colors were not updated");
   }});
   Program.Test("secondary controls retain contrast in Delta themes",()=>{using(var form=new Form())using(var button=new Button()){
    form.Controls.Add(button);var theme=new ThemeProvider();
    theme.Apply(form,"Light",null);Program.True(button.BackColor!=form.BackColor&&button.FlatAppearance.BorderSize>0,"Light button blends into surface");
    theme.Apply(form,"Dark",null);Program.True(button.BackColor!=form.BackColor&&button.FlatAppearance.BorderSize>0,"Dark button blends into surface");
   }});
  }
 }
}
