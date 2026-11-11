namespace DqtGit.App {
 partial class ConflictDialog {
  private System.ComponentModel.IContainer components=null;
  private ThemeProvider themeProvider;
  private System.Windows.Forms.Label pathLabel,guideLabel,oursLabel,theirsLabel,workingLabel;
  private System.Windows.Forms.TextBox oursBox,theirsBox,workingBox;
  private System.Windows.Forms.Button oursButton,theirsButton,editorButton,stageButton,cancelDialogButton;
  private System.Windows.Forms.TableLayoutPanel layout,previewLayout,buttonLayout;
  protected override void Dispose(bool disposing){if(disposing&&components!=null)components.Dispose();base.Dispose(disposing);}
  private void InitializeComponent(){
   this.components=new System.ComponentModel.Container();this.themeProvider=new ThemeProvider(this.components);
   this.pathLabel=new System.Windows.Forms.Label();this.guideLabel=new System.Windows.Forms.Label();this.oursLabel=new System.Windows.Forms.Label();this.theirsLabel=new System.Windows.Forms.Label();this.workingLabel=new System.Windows.Forms.Label();
   this.oursBox=new System.Windows.Forms.TextBox();this.theirsBox=new System.Windows.Forms.TextBox();this.workingBox=new System.Windows.Forms.TextBox();
   this.oursButton=new System.Windows.Forms.Button();this.theirsButton=new System.Windows.Forms.Button();this.editorButton=new System.Windows.Forms.Button();this.stageButton=new System.Windows.Forms.Button();this.cancelDialogButton=new System.Windows.Forms.Button();
   this.layout=new System.Windows.Forms.TableLayoutPanel();this.previewLayout=new System.Windows.Forms.TableLayoutPanel();this.buttonLayout=new System.Windows.Forms.TableLayoutPanel();
   this.SuspendLayout();
   this.layout.Name="layout";this.layout.Dock=System.Windows.Forms.DockStyle.Fill;this.layout.Padding=new System.Windows.Forms.Padding(14);this.layout.ColumnCount=1;this.layout.RowCount=4;
   this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute,35F));this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute,65F));this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent,100F));this.layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute,58F));
   this.pathLabel.Name="pathLabel";this.pathLabel.Dock=System.Windows.Forms.DockStyle.Fill;this.pathLabel.AutoEllipsis=true;this.pathLabel.Text="Conflicted file";
   this.guideLabel.Name="guideLabel";this.guideLabel.Dock=System.Windows.Forms.DockStyle.Fill;this.guideLabel.Text="Review both sides before resolving.";
   this.previewLayout.Name="previewLayout";this.previewLayout.Dock=System.Windows.Forms.DockStyle.Fill;this.previewLayout.ColumnCount=3;this.previewLayout.RowCount=2;
   this.previewLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent,33.33F));this.previewLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent,33.33F));this.previewLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent,33.34F));
   this.previewLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute,28F));this.previewLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent,100F));
   this.oursLabel.Name="oursLabel";this.oursLabel.Text="Ours (stage 2)";this.oursLabel.Dock=System.Windows.Forms.DockStyle.Fill;
   this.theirsLabel.Name="theirsLabel";this.theirsLabel.Text="Theirs (stage 3)";this.theirsLabel.Dock=System.Windows.Forms.DockStyle.Fill;
   this.workingLabel.Name="workingLabel";this.workingLabel.Text="Working file (review before staging)";this.workingLabel.Dock=System.Windows.Forms.DockStyle.Fill;
   this.oursBox.Name="oursBox";this.theirsBox.Name="theirsBox";this.workingBox.Name="workingBox";
   foreach(var box in new[]{this.oursBox,this.theirsBox,this.workingBox}){box.Multiline=true;box.ReadOnly=true;box.WordWrap=false;box.ScrollBars=System.Windows.Forms.ScrollBars.Both;box.Dock=System.Windows.Forms.DockStyle.Fill;box.Font=new System.Drawing.Font("Consolas",9F);}
   this.previewLayout.Controls.Add(this.oursLabel,0,0);this.previewLayout.Controls.Add(this.theirsLabel,1,0);this.previewLayout.Controls.Add(this.workingLabel,2,0);
   this.previewLayout.Controls.Add(this.oursBox,0,1);this.previewLayout.Controls.Add(this.theirsBox,1,1);this.previewLayout.Controls.Add(this.workingBox,2,1);
   this.buttonLayout.Name="buttonLayout";this.buttonLayout.Dock=System.Windows.Forms.DockStyle.Fill;this.buttonLayout.ColumnCount=5;this.buttonLayout.RowCount=1;
   for(int i=0;i<5;i++)this.buttonLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent,20F));
   this.oursButton.Name="oursButton";this.oursButton.Text="Use ours";this.oursButton.Tag="ours";
   this.theirsButton.Name="theirsButton";this.theirsButton.Text="Use theirs";this.theirsButton.Tag="theirs";
   this.editorButton.Name="editorButton";this.editorButton.Text="Edit manually";this.editorButton.Tag="open";
   this.stageButton.Name="stageButton";this.stageButton.Text="Mark resolved";this.stageButton.Tag="stage";this.themeProvider.SetThemeRole(this.stageButton,"Primary");
   this.cancelDialogButton.Name="cancelDialogButton";this.cancelDialogButton.Text="Cancel";this.cancelDialogButton.DialogResult=System.Windows.Forms.DialogResult.Cancel;
   foreach(var button in new[]{this.oursButton,this.theirsButton,this.editorButton,this.stageButton,this.cancelDialogButton}){button.Dock=System.Windows.Forms.DockStyle.Fill;button.Margin=new System.Windows.Forms.Padding(4,5,4,5);}
   this.oursButton.Click+=new System.EventHandler(this.Choose);this.theirsButton.Click+=new System.EventHandler(this.Choose);this.editorButton.Click+=new System.EventHandler(this.Choose);this.stageButton.Click+=new System.EventHandler(this.Choose);
   this.buttonLayout.Controls.Add(this.oursButton,0,0);this.buttonLayout.Controls.Add(this.theirsButton,1,0);this.buttonLayout.Controls.Add(this.editorButton,2,0);this.buttonLayout.Controls.Add(this.stageButton,3,0);this.buttonLayout.Controls.Add(this.cancelDialogButton,4,0);
   this.layout.Controls.Add(this.pathLabel,0,0);this.layout.Controls.Add(this.guideLabel,0,1);this.layout.Controls.Add(this.previewLayout,0,2);this.layout.Controls.Add(this.buttonLayout,0,3);
   this.Controls.Add(this.layout);this.Name="ConflictDialog";this.Text="Resolve conflict";this.Font=new System.Drawing.Font("Segoe UI",10F);
   this.AutoScaleDimensions=new System.Drawing.SizeF(7F,17F);this.AutoScaleMode=System.Windows.Forms.AutoScaleMode.Font;
   this.ClientSize=new System.Drawing.Size(1050,580);this.MinimumSize=new System.Drawing.Size(720,420);this.StartPosition=System.Windows.Forms.FormStartPosition.CenterParent;
   this.CancelButton=this.cancelDialogButton;this.ResumeLayout(false);
  }
 }
}
