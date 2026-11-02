using System;
using System.Drawing;
using System.Windows.Forms;
using DqtGit.App;
namespace DqtGit.Tests {
 internal static class UiTests {
  public static void Run(){
   Program.Test("all owned forms construct without server or configuration",()=>{foreach(Type type in new[]{typeof(MainForm),typeof(InputDialog),typeof(LoginForm),typeof(SettingsForm),typeof(RepositoryDialog),typeof(ActionDialog),typeof(UpdateForm),typeof(PatchForm)})using(var form=(Form)Activator.CreateInstance(type)){Program.True(form.Controls.Count>0,"Empty designer surface: "+type.Name);}});
   Program.Test("theme respects designer color override and never moves controls",()=>{using(var form=new Form())using(var themed=new Panel())using(var manual=new Button()){form.Controls.Add(themed);form.Controls.Add(manual);manual.BackColor=Color.Magenta;manual.ForeColor=Color.Yellow;manual.Location=new Point(31,47);manual.Size=new Size(123,41);var provider=new ThemeProvider();provider.SetUseThemeColors(manual,false);provider.Apply(form,"Dark",null);Program.Equal(Color.Magenta,manual.BackColor);Program.Equal(Color.Yellow,manual.ForeColor);Program.Equal(new Point(31,47),manual.Location);Program.Equal(new Size(123,41),manual.Size);Program.True(themed.BackColor.GetBrightness()<0.3,"Dark theme not applied");provider.Apply(form,"Light",null);Program.True(themed.BackColor.GetBrightness()>0.8,"Light theme not applied");Program.Equal(Color.Magenta,manual.BackColor);}});
   Program.Test("main form design-time constructor needs no Git or network",()=>{using(var form=new MainForm()){Program.True(form.Controls.Count>0,"Designer did not create a usable form");}});
  }
 }
}
