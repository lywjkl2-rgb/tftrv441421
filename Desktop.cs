using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Net;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Text;
using System.Runtime.InteropServices;

public class Scene {
 public string Stage="",Time="",State="",Choice="",Alternative="",Tag="";
}
public class Game {
 public string Name="",Date="",Mode="",Video="",Audio="",Goal="",Notes="";
 public int Rank=4;
 public List<Scene> Scenes=new List<Scene>();
 public override string ToString(){return Rank+"위    "+Name+"   ·   "+Date;}
}
public class Manifest { public string version, sha256; }
public class Lab:Form {
 const string Ver="1.2.1";
 const string Host="https://github.com/lywjkl2-rgb/tftrv441421/releases/";
 static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TFTReviewLab");
 static string Data=Path.Combine(Root,"Notes"),Db=Path.Combine(Data,"games.json"),Ptr=Path.Combine(Root,"active.txt"),Launcher=Path.Combine(Root,"ReviewLab.exe");
 static JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=16777216};
 static string Exe(string v){return Path.Combine(Root,"Review-"+Version.Parse(v)+".exe");}
 static string Active(){return File.Exists(Ptr)?Version.Parse(File.ReadAllText(Ptr)).ToString():Ver;}
 static void Activate(string v){
  File.WriteAllText(Ptr+".new",v);
  if(File.Exists(Ptr))File.Replace(Ptr+".new",Ptr,Ptr+".bak");else File.Move(Ptr+".new",Ptr);
 }
 static bool Ask(string t){return MessageBox.Show(t,"TFT Review Lab",MessageBoxButtons.YesNo)==DialogResult.Yes;}
 static void Tell(string t){MessageBox.Show(t,"TFT Review Lab");}
 static void Link(string dir){
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic l=shell.CreateShortcut(Path.Combine(dir,"TFT Review Lab.lnk"));l.TargetPath=Launcher;l.WorkingDirectory=Root;l.Save();
 }
 static void Install(bool test){
  Directory.CreateDirectory(Data);
  string src=Application.ExecutablePath;
  if(!File.Exists(Launcher))File.Copy(src,Launcher);
  if(!File.Exists(Exe(Ver)))File.Copy(src,Exe(Ver));
  if(!File.Exists(Ptr)||Version.Parse(Active())<Version.Parse(Ver))Activate(Ver);
  if(test)return;
  Link(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));Link(Environment.GetFolderPath(Environment.SpecialFolder.Programs));
  Process.Start(Launcher);
 }
 [STAThread] public static int Main(string[] args){
  SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  bool test=args.Contains("--test");
  try{
   if(test){
    Root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());Data=Path.Combine(Root,"Notes");Db=Path.Combine(Data,"games.json");Ptr=Path.Combine(Root,"active.txt");Launcher=Path.Combine(Root,"ReviewLab.exe");
    Install(true);Activate("0.1.0");Activate(File.ReadAllText(Ptr+".bak"));if(Active()!=Ver)throw new Exception("restore");
    using(var f=new Lab()){f.NewGame();f.name.Text="리롤";f.grid.Rows.Add("3-2","12:05","43G","hold","roll","경제");f.SaveGame();if(Json.Deserialize<List<Game>>(File.ReadAllText(Db))[0].Scenes.Count!=1)throw new Exception("storage");}
    foreach(double k in new[]{1.0,1.25,1.5,1.75,2.0}){
     using(var f=new Lab(k)){
      var surface=f.Controls[0];surface.Size=new Size(f.D(1180),f.D(675));
      f.ValidateLayout(surface);
     }
    }
    string ff=Environment.GetEnvironmentVariable("TEST_ENGINE");
    if(!String.IsNullOrEmpty(ff)){
     if(HashFile(ff)!=BinHash)throw new Exception("Wrong encoder");
     File.Copy(ff,Engine());TestEncode(Root);
    }
    for(int attempt=0; ;attempt++){try{Directory.Delete(Root,true);break;}catch(IOException){if(attempt>=12)throw;System.Threading.Thread.Sleep(400);}}return 0;
   }
   if(args.Contains("--health")){using(var f=new Lab()){}return 0;}
   if(String.Equals(Application.ExecutablePath,Launcher,StringComparison.OrdinalIgnoreCase)){
    try{Process.Start(Exe(Active()));}catch{if(!File.Exists(Ptr+".bak"))throw;Activate(File.ReadAllText(Ptr+".bak"));Process.Start(Exe(Active()));}return 0;
   }
   if(!String.Equals(Application.ExecutablePath,Exe(Ver),StringComparison.OrdinalIgnoreCase)){
    if(Ask("TFT Review Lab "+Ver+" 설치\n\n설치 위치  "+Root+"\n바탕화면과 시작 메뉴에 바로 가기를 만듭니다.\n계속할까요?"))Install(false);return 0;
   }
   bool first;using(var mutex=new System.Threading.Mutex(true,"Local\\TFTReviewLabDesktop",out first)){
    if(!first){Tell("이미 실행 중입니다.");return 0;}
    Application.Run(new Lab());
   }return 0;
  }catch(Exception e){if(test){File.WriteAllText("test-error.txt",e.ToString());return 1;}if(!args.Contains("--health"))Tell(e.Message);return 1;}
 }
 List<Game> games=new List<Game>();Game current;
 ListBox list=new ListBox();TextBox name=new TextBox(),mode=new TextBox(),goal=new TextBox(),notes=new TextBox(),search=new TextBox();
 DateTimePicker date=new DateTimePicker();NumericUpDown rank=new NumericUpDown();
 Label stats=new Label(),status=new Label(),media=new Label();
 DataGridView grid=new DataGridView();bool busy,dirty,loading;
 Color panel=Color.FromArgb(36,35,53),ink=Color.FromArgb(24,23,38),lav=Color.FromArgb(199,178,255);
 Button Btn(string t,Action a){
  Button b=new Button{Text=t,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,MinimumSize=new Size(D(66),D(34)),Margin=new Padding(D(3)),FlatStyle=FlatStyle.Flat,BackColor=panel,ForeColor=lav,Padding=new Padding(D(5),D(2),D(5),D(2))};
  b.FlatAppearance.BorderSize=0;b.Click+=delegate{try{a();}catch(Exception e){Tell(e.Message);}};return b;
 }
 FlowLayoutPanel Row(Control parent,int y,int h){
  var r=new FlowLayoutPanel{Left=D(18),Top=D(y),Height=D(h),Width=parent.ClientSize.Width-D(36),Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top};
  parent.Controls.Add(r);return r;
 }
 Label Txt(string t){return new Label{Text=t,AutoSize=true,Margin=new Padding(D(6),D(8),D(3),D(2)),ForeColor=lav};}
 void Changed(object o,EventArgs e){if(!loading&&current!=null){dirty=true;status.Text="저장하지 않은 변경 사항";}}
 void ValidateLayout(Control p){
  p.PerformLayout();
  foreach(Control c in p.Controls){
   if(c.Right>p.ClientSize.Width+2||c.Bottom>p.ClientSize.Height+2||c.Left<0||c.Top<0)
    throw new Exception("Layout "+factor+" "+c.GetType().Name+" "+c.Text+" "+c.Bounds+" in "+p.ClientSize);
   if(c is Panel)ValidateLayout(c);
  }
 }
 double factor=1;
 int D(int x){return (int)Math.Round(x*factor);}
 public Lab(double testScale=0){
  AutoScaleMode=AutoScaleMode.None;
  var area=Screen.PrimaryScreen.WorkingArea;
  using(var graphics=Graphics.FromHwnd(IntPtr.Zero)){
   factor=testScale>0?testScale:Math.Max(1,Math.Min(graphics.DpiX/96.0,Math.Min((area.Width-48)/1180.0,(area.Height-92)/704.0)));
  }
  Text="TFT Review Lab    /    "+Ver;Font=new Font("Malgun Gothic",D(14),FontStyle.Regular,GraphicsUnit.Pixel);BackColor=ink;ForeColor=Color.White;
  StartPosition=FormStartPosition.CenterScreen;MinimumSize=new Size(740,480);AutoScroll=true;
  ClientSize=new Size(Math.Min(D(1180),area.Width-36),Math.Min(D(780),area.Height-82));
  var surface=new Panel{Width=D(1180),Height=D(780)};Controls.Add(surface);
  if(File.Exists(Db))games=Json.Deserialize<List<Game>>(File.ReadAllText(Db));
  var left=new Panel{Width=D(260),Height=D(780),BackColor=panel,Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Bottom};surface.Controls.Add(left);
  left.Controls.Add(new Label{Text="TFT Review Lab",Left=D(16),Top=D(20),AutoSize=true,Font=new Font(Font.FontFamily,D(23),FontStyle.Bold,GraphicsUnit.Pixel),ForeColor=lav});
  stats.SetBounds(D(18),D(76),D(228),D(64));left.Controls.Add(stats);
  var add=Btn("＋ 경기 등록",NewGame);add.AutoSize=false;add.SetBounds(D(15),D(142),D(225),D(38));add.BackColor=lav;add.ForeColor=ink;left.Controls.Add(add);
  left.Controls.Add(new Label{Text="경기 검색",Left=D(18),Top=D(200),AutoSize=true});search.SetBounds(D(16),D(225),D(226),D(30));left.Controls.Add(search);
  list.SetBounds(D(16),D(265),D(226),D(398));list.Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Bottom;list.BackColor=ink;list.ForeColor=Color.White;list.BorderStyle=BorderStyle.None;list.HorizontalScrollbar=true;left.Controls.Add(list);
  var tools=Row(left,674,95);tools.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;tools.Controls.AddRange(new Control[]{Btn("업데이트",()=>UpdateApp(true)),Btn("버전 복원",Rollback),Btn("기록 폴더",()=>Process.Start(Data)),Btn("사용법",Help)});
  foreach(Button btn in tools.Controls){btn.AutoSize=false;btn.Size=new Size(D(104),D(36));}
  var main=new Panel{Left=D(260),Width=D(920),Height=D(780),Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top|AnchorStyles.Bottom};surface.Controls.Add(main);
  var record=Btn("● 녹화실",Recorder);record.BackColor=lav;record.ForeColor=ink;var header=Row(main,15,55);header.Controls.AddRange(new Control[]{record,Btn("경기 저장",SaveGame),Btn("경기 삭제",DeleteGame),Btn("판단 훈련",Train),Btn("AI 메모 복사",Prompt),Btn("마이크",Mic),Btn("OBS 열기",OBS)});
  var info=Row(main,78,48);name.Width=D(175);mode.Width=D(130);date.Format=DateTimePickerFormat.Short;date.Width=D(164);rank.Minimum=1;rank.Maximum=8;rank.Width=D(64);
  info.Controls.AddRange(new Control[]{Txt("덱"),name,Txt("등수"),rank,Txt("날짜"),date,Txt("운영"),mode});
  Row(main,134,46).Controls.AddRange(new Control[]{Btn("영상 연결",()=>Pick(true)),Btn("영상 재생",()=>Play(video)),Btn("음성 연결",()=>Pick(false)),Btn("음성 재생",()=>Play(audio)),Btn("윈도우 소리 설정",()=>Process.Start("ms-settings:sound"))});
  media.SetBounds(D(22),D(183),D(860),D(29));media.AutoEllipsis=true;main.Controls.Add(media);
  Row(main,214,45).Controls.AddRange(new Control[]{Txt("장면별 복기"),Btn("＋ 장면 추가",()=>{grid.Rows.Add();Changed(null,null);}),Btn("선택 장면 삭제",()=>{if(grid.CurrentRow!=null&&Ask("선택한 장면을 삭제할까요?")){grid.Rows.RemoveAt(grid.CurrentRow.Index);Changed(null,null);}})});
  grid.SetBounds(D(20),D(265),D(875),D(240));grid.Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top|AnchorStyles.Bottom;
  grid.BackgroundColor=panel;grid.GridColor=panel;grid.ForeColor=Color.White;grid.DefaultCellStyle.BackColor=ink;grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(85,65,135);grid.DefaultCellStyle.WrapMode=DataGridViewTriState.True;grid.RowTemplate.Height=D(62);
  grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize;
  grid.ColumnHeadersDefaultCellStyle.Padding=new Padding(0,D(6),0,D(6));
  grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.RowHeadersVisible=false;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
  foreach(string t in new[]{"단계","시간","당시 상황","선택과 이유","대안","태그"}){int i=grid.Columns.Add(t,t);grid.Columns[i].FillWeight=new float[]{60,65,170,170,145,85}[i];grid.Columns[i].SortMode=DataGridViewColumnSortMode.NotSortable;}
  main.Controls.Add(grid);
  var bot=new Panel{Left=D(20),Top=D(516),Height=D(258),Width=D(875),Anchor=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right};main.Controls.Add(bot);
  bot.Controls.Add(new Label{Text="다음 경기 과제",AutoSize=true,ForeColor=lav});goal.SetBounds(D(0),D(28),D(875),D(30));bot.Controls.Add(goal);
  bot.Controls.Add(new Label{Text="복기 노트 · AI 피드백",AutoSize=true,Top=D(68),ForeColor=lav});notes.Multiline=true;notes.ScrollBars=ScrollBars.Vertical;notes.SetBounds(D(0),D(96),D(875),D(103));bot.Controls.Add(notes);
  status.SetBounds(D(0),D(211),D(875),D(36));status.ForeColor=lav;bot.Controls.Add(status);
  foreach(Control c in new Control[]{goal,notes,status})c.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
  foreach(TextBox b in new[]{name,mode,goal,notes,search}){b.BackColor=panel;b.ForeColor=Color.White;b.BorderStyle=BorderStyle.FixedSingle;if(b!=search)b.TextChanged+=Changed;}
  date.ValueChanged+=Changed;rank.ValueChanged+=Changed;grid.CellValueChanged+=(s,e)=>Changed(s,e);grid.CurrentCellDirtyStateChanged+=Changed;
  search.TextChanged+=delegate{RefreshList();};list.Click+=delegate{var g=list.SelectedItem as Game;if(g!=null&&g!=current&&LeaveGame())LoadGame(g);};
  FormClosing+=(s,e)=>{if(busy){e.Cancel=true;Tell("작업이 끝날 때까지 기다려 주세요.");}else e.Cancel=!LeaveGame();};
  Action fit=delegate{
   surface.Size=new Size(Math.Max(D(1180),ClientSize.Width),Math.Max(D(675),ClientSize.Height));
  };
  ClientSizeChanged+=delegate{fit();};fit();
  RefreshList();if(games.Count>0)LoadGame(games[0]);else NewGame();Shown+=delegate{UpdateApp(false);};
 }
 bool LeaveGame(){grid.EndEdit();return !dirty||Ask("저장하지 않은 변경을 버릴까요?");}
 void RefreshList(){
  list.Items.Clear();foreach(var g in games)if((g.Name+" "+g.Mode+" "+g.Notes).IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)>=0)list.Items.Add(g);
  stats.Text=games.Count==0?"저장된 경기 없음\n첫 경기를 기록해 보세요.":String.Format("총 {0}판   ·   평균 {1:0.0}위\n순방률 {2:0}%",games.Count,games.Average(g=>g.Rank),100.0*games.Count(g=>g.Rank<=4)/games.Count);
 }
 void NewGame(){if(LeaveGame())LoadGame(new Game{Date=DateTime.Today.ToString("yyyy-MM-dd")});}
 void LoadGame(Game g){
  loading=true;current=g;name.Text=g.Name;date.Value=DateTime.ParseExact(g.Date,"yyyy-MM-dd",null);rank.Value=g.Rank;mode.Text=g.Mode;goal.Text=g.Goal;notes.Text=g.Notes;
  grid.Rows.Clear();foreach(var r in g.Scenes)grid.Rows.Add(r.Stage,r.Time,r.State,r.Choice,r.Alternative,r.Tag);
  if(grid.Rows.Count==0)grid.Rows.Add();MediaText();status.Text="Ctrl + S 로 경기 저장";loading=dirty=false;
 }
 protected override bool ProcessCmdKey(ref Message m,Keys k){if(k==(Keys.Control|Keys.S)){try{SaveGame();}catch(Exception e){Tell(e.Message);}return true;}return base.ProcessCmdKey(ref m,k);}
 List<Scene> ReadScenes(){
  grid.EndEdit();var a=new List<Scene>();foreach(DataGridViewRow row in grid.Rows){var x=row.Cells.Cast<DataGridViewCell>().Select(c=>Convert.ToString(c.Value)).ToArray();if(x.Any(t=>t.Length>0))a.Add(new Scene{Stage=x[0],Time=x[1],State=x[2],Choice=x[3],Alternative=x[4],Tag=x[5]});}return a;
 }
 void Write(List<Game> data){
  File.WriteAllText(Db+".tmp",Json.Serialize(data));if(File.Exists(Db))File.Replace(Db+".tmp",Db,Db+".bak");else File.Move(Db+".tmp",Db);games=data;RefreshList();
 }
 string video="",audio="";
 void SaveGame(){
  if(name.Text.Trim()==""){Tell("덱 이름을 입력하세요.");return;}
  var g=new Game{Name=name.Text.Trim(),Mode=mode.Text,Rank=(int)rank.Value,Date=date.Value.ToString("yyyy-MM-dd"),Notes=notes.Text,Goal=goal.Text,Video=video,Audio=audio,Scenes=ReadScenes()};
  var data=games.Where(x=>x!=current).ToList();data.Insert(0,g);Write(data);current=g;dirty=false;status.Text="저장 완료 · "+DateTime.Now.ToShortTimeString();
 }
 void DeleteGame(){if(games.Contains(current)&&Ask("이 경기 기록만 삭제할까요?")){Write(games.Where(g=>g!=current).ToList());dirty=false;NewGame();}}
 void MediaText(){video=current.Video;audio=current.Audio;ShowPaths();}
 void ShowPaths(){media.Text="영상   "+Path.GetFileName(video)+"     /     음성   "+Path.GetFileName(audio);}
 void Pick(bool v){using(var d=new OpenFileDialog{Filter=v?"Video|*.mp4;*.mkv;*.webm;*.mov;*.avi":"Audio|*.wav;*.mp3;*.m4a;*.aac;*.ogg"})if(d.ShowDialog()==DialogResult.OK){if(v)video=d.FileName;else audio=d.FileName;ShowPaths();Changed(null,null);}}
 void Play(string p){if(!File.Exists(p)){Tell("먼저 파일을 연결하세요.");return;}if(!new[]{".mp4",".webm",".mkv",".mov",".avi",".wav",".mp3",".m4a",".aac",".ogg"}.Contains(Path.GetExtension(p).ToLowerInvariant()))return;Process.Start(p);}
 void Train(){var a=games.SelectMany(g=>g.Scenes).Where(s=>s.State!="").ToList();if(a.Count==0){Tell("당시 상황을 작성하고 저장해 주세요.");return;}var x=a[new Random().Next(a.Count)];if(Ask(x.Stage+"  "+x.State+"\n\n어떻게 하시겠습니까? 생각한 뒤 예를 누르면 이전 판단이 표시됩니다."))Tell("당시 선택   "+x.Choice+"\n대안   "+x.Alternative);}
 void Prompt(){var a=ReadScenes();if(a.Count==0){Tell("장면을 먼저 입력하세요.");return;}Clipboard.SetText("롤체 사후 복기입니다. 각 시점까지의 정보만 보고 판단 근거, 대안과 중단 기준을 평가하고 다음 경기 과제 한 가지를 제안하세요. 정보가 부족하면 평가를 보류하세요.\r\n"+String.Join("\r\n",a.Select(x=>x.Stage+" / "+x.State+" / "+x.Choice)));status.Text="최종 등수를 제외한 메모를 복사했습니다. ChatGPT에 붙여 넣으세요.";}
 void Help(){Tell("녹화실에서 10초 테스트 후 녹화 시작을 누르세요. 종료 후 시간과 당시 상황을 입력하세요. 재생은 Windows 기본 플레이어로 열립니다.\n\n저장 단축키 Ctrl+S · 기록 위치 "+Data+"\n업데이트는 GitHub에서 내려받습니다. 녹화 파일은 이동하거나 전송하지 않습니다.");}
 void OBS(){string p=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"obs-studio","bin","64bit","obs64.exe");if(!File.Exists(p)){Tell("기본 폴더에 OBS가 없습니다.");return;}Process.Start(new ProcessStartInfo(p){WorkingDirectory=Path.GetDirectoryName(p)});}
 [DllImport("winmm.dll",CharSet=CharSet.Unicode)]static extern int mciSendString(string cmd,StringBuilder ret,int len,IntPtr hwnd);
 static void Sound(string cmd){int n=mciSendString(cmd,null,0,IntPtr.Zero);if(n!=0)throw new Exception("마이크 오류 "+n+" · 기본 장치와 권한을 확인하세요.");}
 async void Mic(){
  if(busy||!Ask("기본 마이크로 8초간 녹음하고 재생할까요? 임시 파일은 재생 후 삭제합니다."))return;
  busy=true;string p=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".wav");
  try{Sound("open new type waveaudio alias tftmic");Sound("record tftmic");for(int i=8;i>0;i--){status.Text="마이크 녹음 중 · "+i+"초";await Task.Delay(1000);}
   Sound("stop tftmic");Sound("save tftmic \""+p+"\"");Sound("close tftmic");status.Text="다시 듣는 중";
   await Task.Run(()=>{using(var s=new System.Media.SoundPlayer(p))s.PlaySync();});
  }catch(Exception e){Tell(e.Message);}finally{busy=false;mciSendString("close tftmic",null,0,IntPtr.Zero);try{File.Delete(p);}catch{}status.Text="테스트 종료";}
 }
 class Client:WebClient {protected override WebRequest GetWebRequest(Uri u){var r=base.GetWebRequest(u);r.Timeout=15000;return r;}}
 static void Verify(string file){
  using(var p=Process.Start(file,"--health")){if(!p.WaitForExit(15000)||p.ExitCode!=0)throw new Exception("실행 검사 실패");}
 }
 void Rollback(){
  if(busy)return;if(!File.Exists(Ptr+".bak")){Tell("저장된 이전 버전이 없습니다.");return;}
  string v=Version.Parse(File.ReadAllText(Ptr+".bak")).ToString();if(!Ask("다음 실행부터 "+v+" 버전으로 복원할까요?"))return;
  Verify(Exe(v));Activate(v);Tell("복원 완료 · 앱을 다시 열어 주세요.");
 }
 async void UpdateApp(bool manual){
  if(busy){if(manual)Tell("진행 중인 작업을 마친 뒤 다시 시도하세요.");return;}
  string tmp=Path.Combine(Root,Guid.NewGuid()+".exe");
  try{
   if(Active()!=Ver){Tell("앱을 닫고 다시 실행하세요.");return;}
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   using(var c=new Client()){
    c.Headers.Add("User-Agent","TFTReviewLab");c.Encoding=Encoding.UTF8;
    string data=await c.DownloadStringTaskAsync(new Uri(Host+"latest/download/desktop.json"));
    Manifest m=Json.Deserialize<Manifest>(data.TrimStart('\uFEFF'));
    string v=Version.Parse(m.version).ToString();
    if(Version.Parse(v)<=Version.Parse(Ver)){if(manual)Tell("최신 버전입니다.");return;}
    if(busy||Active()!=Ver||!Ask("GitHub에서 "+v+" 버전을 받아 다음 실행에 적용할까요?"))return;
    busy=true;status.Text="업데이트 다운로드 중";
    try{
     await c.DownloadFileTaskAsync(new Uri(Host+"download/v"+v+"/TFTReviewLab-Setup.exe"),tmp);
     using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(tmp))).Replace("-","").ToLowerInvariant()!=m.sha256)throw new Exception("파일 검증 실패");
     Verify(tmp);
     if(File.Exists(Exe(v)))File.Replace(tmp,Exe(v),Exe(v)+".bak");else File.Move(tmp,Exe(v));
     Activate(v);Tell("업데이트 완료 · 기록을 저장하고 다시 실행하세요.");
    }finally{busy=false;status.Text="";if(File.Exists(tmp))File.Delete(tmp);}
   }
  }catch(Exception e){if(manual)Tell("업데이트 확인 실패 · "+e.Message);else status.Text="오프라인 사용 중 · 업데이트 버튼으로 재시도";}
 }
 const string Package="https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip",ZipHash="b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd",BinHash="ed8f66cb877087a96f5bbb40a2944f0e764f2ad8870d5cb647360d912e62bc07";
 static string HashFile(string path){using(var s=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","").ToLowerInvariant();}
 static string Engine(){return Path.Combine(Root,"ffmpeg-"+BinHash.Substring(0,10)+".exe");}
 static string Recordings(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"TFT Review Lab");}
 static string Q(string x){if(x.Contains("\""))throw new Exception("입력 장치 이름을 확인하세요.");return "\""+x+"\"";}
 static ProcessStartInfo FF(string args){
  return new ProcessStartInfo(Engine(),"-hide_banner "+args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,StandardErrorEncoding=Encoding.UTF8,RedirectStandardInput=true};
 }
 static List<string> Inputs(){
  var names=new List<string>();
  using(var p=Process.Start(FF("-list_devices true -f dshow -i dummy"))){
   string log=p.StandardError.ReadToEnd();p.WaitForExit();
   foreach(string line in log.Split('\n')){
    int a=line.IndexOf('"'),b=line.LastIndexOf('"');
    if(a>=0&&b>a&&line.Contains("(audio)"))names.Add(line.Substring(a+1,b-a-1));
   }
  }
  return names.Distinct().ToList();
 }
 static string Encode(string file,bool mic){
  return " -map 0:v:0 "+(mic?"-map 1:a:0 -c:a aac -b:a 128k ":"-an ")+
  "-vf \"scale=1280:720:force_original_aspect_ratio=decrease:force_divisible_by=2\" -c:v libx264 -preset ultrafast -threads 3 -pix_fmt yuv420p -crf 23 -maxrate 4000k -bufsize 8000k -g 30 -movflags +frag_keyframe+empty_moov -n "+Q(file);
 }
 static void TestEncode(string folder){
  var file=Path.Combine(folder,"test.mp4");
  using(var p=Process.Start(FF("-loglevel error -f lavfi -i testsrc2=size=1600x900:rate=15 -f lavfi -i sine=frequency=400 -t 2"+Encode(file,true)))){
   string errors=p.StandardError.ReadToEnd();p.WaitForExit();if(p.ExitCode!=0||new FileInfo(file).Length<1024)throw new Exception(errors);
  }
  using(var p=Process.Start(FF("-v error -i "+Q(file)+" -map 0:v -map 0:a -f null -"))){string err=p.StandardError.ReadToEnd();p.WaitForExit();if(p.ExitCode!=0)throw new Exception(err);}
 }
 async Task Prepare(Label report){
  string exe=Engine();
  if(File.Exists(exe)&&await Task.Run(()=>HashFile(exe)==BinHash))return;
  if(!Ask("처음 한 번 GitHub의 GyanD FFmpeg 녹화 엔진을 다운로드할까요?\n앱 전용 폴더에만 설치합니다. OBS는 필요 없습니다."))throw new Exception("다운로드를 취소했습니다.");
  string zip=Path.Combine(Root,Guid.NewGuid()+".zip"),temp=zip+".tmp";
  try{
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   using(var client=new WebClient()){
    client.Headers.Add("User-Agent","TFTReviewLab");
    client.DownloadProgressChanged+=(s,e)=>report.Text="녹화 엔진 준비 중   "+e.ProgressPercentage+"%";
    await client.DownloadFileTaskAsync(new Uri(Package),zip);
   }
   report.Text="녹화 엔진 무결성 확인 중";
   await Task.Run(()=>{
    if(HashFile(zip)!=ZipHash)throw new Exception("녹화 엔진 다운로드 검증 실패");
    using(var a=System.IO.Compression.ZipFile.OpenRead(zip))
    using(var s=a.Entries.Single(e=>e.FullName.EndsWith("/bin/ffmpeg.exe",StringComparison.OrdinalIgnoreCase)).Open())
    using(var f=File.Create(temp))s.CopyTo(f);
    if(HashFile(temp)!=BinHash)throw new Exception("녹화 엔진 파일 검증 실패");
    if(File.Exists(exe))File.Delete(exe);File.Move(temp,exe);
   });
  }finally{File.Delete(zip);File.Delete(temp);}
 }
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 void Recorder(){
  if(busy||!LeaveGame())return;
  busy=true;
  try{
   var dir=Recordings();Directory.CreateDirectory(dir);
   using(var w=new Form{AutoScaleMode=AutoScaleMode.None,Text="TFT Review Lab · 녹화실",StartPosition=FormStartPosition.CenterScreen,Font=Font,BackColor=ink,ForeColor=Color.White,ClientSize=new Size(D(680),D(410)),FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false}){
    var title=new Label{Text="주 모니터 화면 + 마이크",Font=new Font(Font.FontFamily,D(21),FontStyle.Bold,GraphicsUnit.Pixel),AutoSize=true,Left=D(24),Top=D(20)};
    var hint=new Label{Text="전체 화면에 보이는 알림도 녹화됩니다. 게임은 테두리 없는 창 모드를 권장합니다.\n게임 소리는 제외됩니다. 녹화 중에는 창을 최소화해도 됩니다.",Left=D(25),Top=D(68),Width=D(635),Height=D(54)};
    var input=new ComboBox{Left=D(25),Top=D(133),Width=D(620),DropDownStyle=ComboBoxStyle.DropDownList};
    var report=new Label{Left=D(25),Top=D(185),Width=D(630),Height=D(55),ForeColor=lav,Text="마이크 확인 중"};
    var buttons=Row(w,240,55);var more=Row(w,310,72);
    var test=Btn("10초 테스트",delegate{});var start=Btn("● 녹화 시작",delegate{});var stop=Btn("■ 녹화 종료",delegate{});
    start.BackColor=lav;start.ForeColor=ink;stop.BackColor=Color.FromArgb(155,49,72);stop.ForeColor=Color.White;
    string last="",match="";bool working=false,ending=false;
    var play=Btn("다시 듣기 · 보기",()=>Play(last));var attach=Btn("이 경기 복기",()=>w.Close());
    var refresh=Btn("장치 새로고침",delegate{});
    buttons.Controls.AddRange(new Control[]{test,start,stop,play});
    more.Controls.AddRange(new Control[]{attach,Btn("녹화 폴더",()=>Process.Start(dir)),refresh,Btn("소리 설정",()=>Process.Start("ms-settings:sound"))});
    w.Controls.AddRange(new Control[]{title,hint,input,report});
    Action<bool> running=on=>{working=on;start.Enabled=test.Enabled=!on&&input.SelectedIndex>=0;input.Enabled=refresh.Enabled=!on;play.Enabled=!on&&File.Exists(last);attach.Enabled=!on&&File.Exists(match);stop.Enabled=false;};
    w.FormClosing+=(s,e)=>{if(working){e.Cancel=true;report.Text="녹화 중이면 먼저 녹화 종료를 누르세요. 준비 중이면 잠시 기다려 주세요.";}};
    Action init=async delegate{
     running(true);input.Items.Clear();
     try{
      await Prepare(report);
      var names=await Task.Run(()=>Inputs());
      foreach(string n in names)input.Items.Add(n);
      input.Items.Add("화면만 녹화 · 마이크 제외");input.SelectedIndex=0;
      report.Text=names.Count>0?"입력 장치를 확인한 뒤 10초 테스트를 해 보세요.":"마이크를 찾지 못했습니다. 권한과 장치 연결을 확인하세요.";
     }catch(Exception e){report.Text=e.Message+" · 장치 새로고침으로 재시도";}
     finally{running(false);}
    };
    refresh.Click+=delegate{init();};w.Shown+=delegate{init();};
    Process rec=null;
    Action quit=delegate{if(rec==null||ending)return;ending=true;stop.Enabled=false;report.Text="녹화 파일 저장 중";try{rec.StandardInput.WriteLine("q");rec.StandardInput.Flush();}catch{}};
    stop.Click+=delegate{quit();};
    Func<bool,Task> run=async trial=>{
     running(true);ending=false;var log=new StringBuilder();
     string file=Path.Combine(dir,(trial?"Test-":"TFT-")+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".mp4");
     try{
      bool mic=input.SelectedIndex<input.Items.Count-1;
      if(!mic&&!Ask("마이크 없이 화면만 녹화할까요?"))return;
      var drive=new DriveInfo(Path.GetPathRoot(dir));if(drive.AvailableFreeSpace<(trial?150L:2500L)*1024*1024)throw new Exception("저장 공간을 확보하세요.");
      var b=Screen.PrimaryScreen.Bounds;
      string opt="-loglevel warning -nostats -thread_queue_size 8 -f gdigrab -framerate 15 -offset_x 0 -offset_y 0 -video_size "+b.Width+"x"+b.Height+" -i desktop ";
      if(mic)opt+="-thread_queue_size 128 -f dshow -i "+Q("audio="+input.Text)+" ";
      if(trial)opt+="-t 10 ";
      rec=new Process{StartInfo=FF(opt+Encode(file,mic))};
      rec.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)lock(log){if(log.Length>10000)log.Clear();log.AppendLine(e.Data);}};
      rec.Start();rec.BeginErrorReadLine();stop.Enabled=true;var sw=Stopwatch.StartNew();
      report.Text="녹화 시작 중";var done=Task.Run(()=>rec.WaitForExit());
      while(!done.IsCompleted){
       await Task.WhenAny(done,Task.Delay(500));
       if(done.IsCompleted||ending)continue;
       var f=new FileInfo(file);long size=f.Exists?f.Length:0;
       report.Text=(trial?"10초 테스트":"녹화 중")+"   "+sw.Elapsed.ToString(@"hh\:mm\:ss")+"   ·   "+(size/1048576.0).ToString("0.0")+" MB"+(mic?"   ·   마이크 포함":"   ·   화면만");
       w.Text="● "+report.Text;
       if(drive.AvailableFreeSpace<100L*1024*1024)quit();
      }
      await done;
      if(rec.ExitCode!=0||!File.Exists(file)||new FileInfo(file).Length<4096){
       File.WriteAllText(Path.Combine(dir,"recording-error.txt"),log.ToString());
       throw new Exception("녹화 실패 · 마이크와 권한을 확인하세요. 녹화 폴더의 recording-error.txt에 원인이 기록됩니다.");
      }
      last=file;
      if(!trial)match=file;
      report.Text=trial?"테스트 저장 완료 · 화면과 목소리를 확인하세요.":"저장 완료 · "+Path.GetFileName(file);
      if(trial)Play(file);
     }catch(Exception ex){report.Text=ex.Message;}
     finally{if(rec!=null){try{if(!rec.HasExited){quit();awaitClose(rec);}}catch{}rec.Dispose();rec=null;}w.Text="TFT Review Lab · 녹화실";running(false);}
    };
    start.Click+=async delegate{await run(false);};test.Click+=async delegate{await run(true);};
    w.ShowDialog(this);
    if(File.Exists(match)){LoadGame(new Game{Date=DateTime.Today.ToString("yyyy-MM-dd"),Video=match});name.Text="TFT "+DateTime.Now.ToString("HH:mm");status.Text="녹화본 연결 완료 · 덱과 등수를 입력하고 경기 저장을 누르세요.";}
   }
  }finally{busy=false;}
 }
 static void awaitClose(Process p){if(!p.WaitForExit(8000))p.Kill();}
}
