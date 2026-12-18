using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

sealed class ActionKey:Button{
 readonly int id;
 bool hover,held;
 internal ActionKey(int number,Action click){
  id=number;UseMnemonic=false;Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
  SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
  Click+=(s,e)=>click();MouseEnter+=(s,e)=>{hover=true;Invalidate();};MouseLeave+=(s,e)=>{hover=held=false;Invalidate();};
  MouseDown+=(s,e)=>{held=true;Invalidate();};MouseUp+=(s,e)=>{held=false;Invalidate();};
  GotFocus+=(s,e)=>Invalidate();LostFocus+=(s,e)=>Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
  e.Graphics.Clear(id==2?Design.Col(0x182a34):Design.Bg);
  e.Graphics.ScaleTransform(Width/(id==0?418f:id==1?168f:106f),Height/(id==2?38f:52f));
  Design.Button(e.Graphics,id,Text,hover,held,Focused && ShowFocusCues,Enabled);
 }
}

sealed class Setup:Form{
 readonly ActionKey play,more,change;
 readonly ContextMenuStrip menu=new ContextMenuStrip();
 readonly ToolTip hint=new ToolTip();
 readonly Bitmap banner;
 readonly float scale;
 string root="",message="";
 bool busy=false;
 int progress=-1;
 Color tone=Design.Soft;
 int Px(int v){return (int)Math.Round(v*scale);}
 ActionKey Add(int i,string title,int x,int y,int w,int h,Action click){
  var b=new ActionKey(i,click){TabIndex=i,Text=title};
  b.SetBounds(Px(x),Px(y),Px(w),Px(h));Controls.Add(b);return b;
 }
 public Setup(){
  SuspendLayout();DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
  Text=Design.Name;AccessibleName=Design.Name;FormBorderStyle=FormBorderStyle.FixedSingle;
  MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  BackColor=Design.Bg;ForeColor=Design.Ink;
  using(var g=CreateGraphics()){
   var size=Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
   scale=Math.Min(g.DpiX/96f,Math.Min((size.Width-32f)/Design.W,(size.Height-74f)/Design.H));
  }
  ClientSize=new Size(Px(Design.W),Px(Design.H));
  try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
  banner=Design.Banner(ClientSize.Width);
  play=Add(0,"Install & Play",32,324,418,52,()=>{if(root=="")Pick();else Run("play");});
  more=Add(1,"More options",464,324,168,52,()=>menu.Show(more,new Point(more.Width,0),ToolStripDropDownDirection.AboveLeft));
  change=Add(2,"Change",508,209,106,38,Pick);
  menu.ShowImageMargin=false;menu.Font=new Font("Segoe UI",10f);
  menu.Items.Add(Install.Small?"Update only":"Install only",null,(s,e)=>Run("install"));
  menu.Items.Add("Verify files",null,(s,e)=>Run("verify"));
  menu.Items.Add("Details",null,(s,e)=>Info());
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add(Install.Small?"Restore Private Magic Chests R4…":"Uninstall…",null,(s,e)=>Run(Install.Small?"restore":"uninstall"));
  FormClosing+=(s,e)=>{if(busy && e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
  SetFolder(Install.Detect());
  ResumeLayout(false);
 }
 protected override void Dispose(bool managed){
  if(managed){if(banner!=null)banner.Dispose();hint.Dispose();menu.Dispose();}
  base.Dispose(managed);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  if(banner==null)return;
  e.Graphics.DrawImageUnscaled(banner,0,0);
  e.Graphics.ScaleTransform(scale,scale);
  Design.Body(e.Graphics,root,message,progress,tone);
 }
 void Status(string s,Color color,int pct=-1){
  message=s;tone=color;progress=pct;AccessibleDescription=message;Invalidate();
 }
 void SetFolder(string folder){
  messageDetail="";root=folder;change.Visible=root!="";
  hint.SetToolTip(change,root==""?"Locate enshrouded.exe":root);
  change.AccessibleDescription=root;
  play.Text=root==""?"Choose game":Install.Primary(root);
  Status(root==""?"Check Steam under Manage → Browse local files.":play.Text=="Play"?"Press F8 near a Magic Chest or Quick Stack Station.":play.Text=="Update & Play"?"Close Enshrouded before updating.":Install.Hint(root),Design.Soft);
 }
 void Pick(){
  using(var d=new OpenFileDialog{Title="Choose enshrouded.exe",Filter="Enshrouded|enshrouded.exe",CheckFileExists=true,RestoreDirectory=true}){
   if(Directory.Exists(root))d.InitialDirectory=root;
   if(d.ShowDialog(this)!=DialogResult.OK)return;
   try{SetFolder(Install.Folder(d.FileName));}
   catch(Exception ex){Error(ex.Message);}
  }
 }
 void Info(){
  MessageBox.Show(this,Design.Name+"  ·  R5\nWindows x64  ·  Steam build 27410447\n"+(Install.Small?"Uses the Kiln runtime already installed.":"Smart setup · Reuses matching Kiln 0.2.0-dev.33.8.")+
   "\n\n"+(root==""?"Game folder not selected.":root)+"\n\nPress F8 near a Magic Chest or Quick Stack Station. Press Esc to close.\n\n"+(messageDetail==""?message:messageDetail),"Details",MessageBoxButtons.OK,MessageBoxIcon.Information);
 }
 void Error(string why){
  Status("Setup needs your attention. See More options for details.",Design.Gold);
  messageDetail=why;MessageBox.Show(this,why,"Setup",MessageBoxButtons.OK,MessageBoxIcon.Warning);
 }
 string messageDetail="";
 async void Run(string mode){
  if(busy)return;
  if(root==""){Pick();return;}
  if(mode=="uninstall" && MessageBox.Show(this,"Remove Private Magic Chests? Shared Kiln files will stay. A bundled loader may be removed when no other mods are detected.","Uninstall",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  if(mode=="restore" && MessageBox.Show(this,"Replace this mod with Private Magic Chests R4? Your server settings stay in place.","Restore previous release",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  busy=true;messageDetail="";play.Enabled=more.Enabled=change.Enabled=false;
  play.Text=mode=="verify"?"Verifying…":mode=="uninstall"?"Removing…":mode=="restore"?"Restoring…":play.Text=="Play"?"Checking…":play.Text=="Update & Play"?"Updating…":"Installing…";
  Status("Checking your game…",Design.Soft,0);
  try{
   string result=await Task.Run(()=>Install.Run(root,mode,(n,t)=>BeginInvoke(new Action(()=>{if(busy)Status(t,Design.Soft,n);}))));
   messageDetail=result;
   Status(mode=="verify"?"Files verified. See Details for the full check.":result,Design.Teal);
   if(mode=="play"){
    try{
     Process.Start(new ProcessStartInfo("steam://rungameid/1203620"){UseShellExecute=true});
     Status("Press F8 near a Magic Chest or Quick Stack Station.",Design.Teal);
    }catch{Status("Ready to play. Open Enshrouded in Steam.",Design.Gold);}
   }
  }catch(Exception e){Error(e.Message);}
  finally{
   busy=false;play.Text=Install.Primary(root);play.Enabled=more.Enabled=change.Enabled=true;
   play.Focus();Invalidate(true);
  }
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern bool SetProcessDPIAware();
 [STAThread]static void Main(){
  if(Environment.OSVersion.Platform==PlatformID.Win32NT)SetProcessDPIAware();
  bool created;
  using(var once=new Mutex(true,@"Local\AshborneSetup_04",out created)){
   if(!created){MessageBox.Show("Setup is already open.");return;}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Setup());
  }
 }
}
