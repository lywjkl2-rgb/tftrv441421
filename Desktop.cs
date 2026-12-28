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
 const string Ver="1.2.6";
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
 static bool CanLaunchExisting(){
  if(!File.Exists(Ptr)||!File.Exists(Launcher))return false;
  string v=Active();
  return Version.Parse(v)>=Version.Parse(Ver)&&File.Exists(Exe(v));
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
    if(CanLaunchExisting())throw new Exception("fresh install");
    Install(true);if(!CanLaunchExisting())throw new Exception("repeat setup");
    Activate("0.1.0");if(CanLaunchExisting())throw new Exception("old version");Activate(File.ReadAllText(Ptr+".bak"));if(Active()!=Ver)throw new Exception("restore");
    using(var f=new Lab()){f.NewGame();f.name.Text="리롤";f.grid.Rows.Add("3-2","12:05","43G","hold","roll","경제");f.SaveGame();if(Json.Deserialize<List<Game>>(File.ReadAllText(Db))[0].Scenes.Count!=1)throw new Exception("storage");
     f.NewGame();f.name.Text="B";f.SaveGame();f.LoadGame(f.games[1]);f.notes.Text="edited";f.SaveGame();
     if(f.games.Count!=2||f.games[1].Name!="리롤"||f.games[1].Notes!="edited"||f.list.SelectedIndex!=1)throw new Exception("edit order");
     if(!f.ReviewText().Contains("3-2 | 12:05 | 43G"))throw new Exception("review text");
    }
    File.WriteAllText(Db,new string('\0',64));
    using(var f=new Lab()){
     if(f.games.Count!=2)throw new Exception("backup restore");
     f.notes.Text="again";f.SaveGame();
    }
    if(ParseGames(File.ReadAllText(Db)).Count!=2||ParseGames(File.ReadAllText(Db+".bak"))==null||Directory.GetFiles(Data,"games-broken-*.json").Length!=1)throw new Exception("broken file kept");
    if(ParseGames("")!=null||ParseGames("{")!=null||ParseGames("[]").Count!=0)throw new Exception("parse");
    if(!Usable(0,5000,3,true)||Usable(0,100,3,true)||!Usable(-1,900000,600,false)||Usable(-1,900000,600,true)||Usable(-1,900000,5,false))throw new Exception("recording check");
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
     foreach(bool audioOn in new[]{true,false}){
      var bundle=MakeBundle(Path.Combine(Root,"test.mp4"),Root,1,audioOn,audioOn?"memo":null,System.Threading.CancellationToken.None,delegate(string s){});
      using(var z=System.IO.Compression.ZipFile.OpenRead(bundle.PathName)){
       if(bundle.Frames!=2||bundle.Sound!=audioOn||z.GetEntry("timeline.csv")==null||z.GetEntry("frame-0002.jpg")==null||(z.GetEntry("voice.m4a")!=null)!=audioOn||(z.GetEntry("review.txt")!=null)!=audioOn)throw new Exception("Export check");
      }
     }
    }
    for(int attempt=0; ;attempt++){try{Directory.Delete(Root,true);break;}catch(IOException){if(attempt>=12)throw;System.Threading.Thread.Sleep(400);}}return 0;
   }
   if(args.Contains("--health")){using(var f=new Lab()){}return 0;}
   if(String.Equals(Application.ExecutablePath,Launcher,StringComparison.OrdinalIgnoreCase)){
    try{Process.Start(Exe(Active()));}catch{if(!File.Exists(Ptr+".bak"))throw;Activate(File.ReadAllText(Ptr+".bak"));Process.Start(Exe(Active()));}return 0;
   }
   if(!String.Equals(Application.ExecutablePath,Exe(Ver),StringComparison.OrdinalIgnoreCase)){
    if(CanLaunchExisting()){Process.Start(Launcher);return 0;}
    if(File.Exists(Launcher)&&File.Exists(Ptr)&&File.Exists(Exe(Active()))){
     if(Ask("설치된 버전 "+Active()+"을 "+Ver+" 버전으로 업데이트할까요?"))Install(false);
     else Process.Start(Launcher);
     return 0;
    }
    if(Ask("TFT Review Lab "+Ver+" 설치\n\n설치 위치  "+Root+"\n바탕화면과 시작 메뉴에 바로 가기를 만듭니다.\n계속할까요?"))Install(false);return 0;
   }
   string fixedLink=Path.Combine(Root,"shortcut-"+Ver+".ok");
   if(!File.Exists(fixedLink)){
    try{Link(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));Link(Environment.GetFolderPath(Environment.SpecialFolder.Programs));File.WriteAllText(fixedLink,"");}catch{}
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
  string notice=ReadGames();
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
  Row(main,214,45).Controls.AddRange(new Control[]{Txt("장면별 복기"),Btn("분석 자료 만들기",ExportReview),Btn("＋ 장면 추가",()=>{grid.Rows.Add();Changed(null,null);}),Btn("선택 장면 삭제",()=>{if(grid.CurrentRow!=null&&Ask("선택한 장면을 삭제할까요?")){grid.Rows.RemoveAt(grid.CurrentRow.Index);Changed(null,null);}})});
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
  search.TextChanged+=delegate{RefreshList();};list.Click+=delegate{var g=list.SelectedItem as Game;if(g==null||g==current)return;if(LeaveGame())LoadGame(g);else SelectCurrent();};
  FormClosing+=(s,e)=>{if(busy){e.Cancel=true;Tell("작업이 끝날 때까지 기다려 주세요.");}else e.Cancel=!LeaveGame();};
  Action fit=delegate{
   surface.Size=new Size(Math.Max(D(1180),ClientSize.Width),Math.Max(D(675),ClientSize.Height));
  };
  ClientSizeChanged+=delegate{fit();};fit();
  RefreshList();if(games.Count>0)LoadGame(games[0]);else NewGame();if(notice!="")status.Text=notice;Shown+=delegate{UpdateApp(false);};
 }
 bool dbBroken;
 static List<Game> ParseGames(string text){
  List<Game> a;
  try{a=Json.Deserialize<List<Game>>(text);}catch(ArgumentException){return null;}catch(InvalidOperationException){return null;}
  if(a==null)return null;
  a.RemoveAll(g=>g==null);
  foreach(var g in a){if(g.Scenes==null)g.Scenes=new List<Scene>();g.Scenes.RemoveAll(s=>s==null);g.Rank=Math.Max(1,Math.Min(8,g.Rank));}
  return a;
 }
 string ReadGames(){
  if(!File.Exists(Db))return "";
  var a=ParseGames(File.ReadAllText(Db));
  if(a!=null){games=a;return "";}
  dbBroken=true;
  a=File.Exists(Db+".bak")?ParseGames(File.ReadAllText(Db+".bak")):null;
  if(a==null)return "기록 파일이 손상되어 빈 목록으로 시작합니다. 손상된 파일은 기록 폴더에 보관합니다.";
  games=a;return "기록 파일이 손상되어 직전 백업에서 "+a.Count+"판을 불러왔습니다.";
 }
 bool LeaveGame(){
  grid.EndEdit();if(!dirty)return true;
  var answer=MessageBox.Show("변경 사항을 저장할까요?\n\n예: 저장    아니요: 저장하지 않음    취소: 계속 편집","TFT Review Lab",MessageBoxButtons.YesNoCancel);
  if(answer==DialogResult.No)return true;
  if(answer!=DialogResult.Yes)return false;
  try{SaveGame();}catch(Exception e){Tell("저장 실패 · "+e.Message);}
  return !dirty;
 }
 void SelectCurrent(){list.SelectedIndex=current==null?-1:list.Items.IndexOf(current);}
 void RefreshList(){
  list.Items.Clear();foreach(var g in games)if((g.Name+" "+g.Mode+" "+g.Notes).IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)>=0)list.Items.Add(g);
  SelectCurrent();
  stats.Text=games.Count==0?"저장된 경기 없음\n첫 경기를 기록해 보세요.":String.Format("총 {0}판   ·   평균 {1:0.0}위\n순방률 {2:0}%",games.Count,games.Average(g=>g.Rank),100.0*games.Count(g=>g.Rank<=4)/games.Count);
 }
 void NewGame(){if(LeaveGame())LoadGame(new Game{Date=DateTime.Today.ToString("yyyy-MM-dd")});}
 void LoadGame(Game g){
  loading=true;current=g;name.Text=g.Name;DateTime day;date.Value=DateTime.TryParseExact(g.Date,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out day)&&day>=date.MinDate&&day<=date.MaxDate?day:DateTime.Today;rank.Value=g.Rank;mode.Text=g.Mode;goal.Text=g.Goal;notes.Text=g.Notes;
  grid.Rows.Clear();foreach(var r in g.Scenes)grid.Rows.Add(r.Stage,r.Time,r.State,r.Choice,r.Alternative,r.Tag);
  if(grid.Rows.Count==0)grid.Rows.Add();MediaText();status.Text="Ctrl + S 로 경기 저장";loading=dirty=false;SelectCurrent();
 }
 protected override bool ProcessCmdKey(ref Message m,Keys k){if(k==(Keys.Control|Keys.S)){try{SaveGame();}catch(Exception e){Tell(e.Message);}return true;}return base.ProcessCmdKey(ref m,k);}
 List<Scene> ReadScenes(){
  grid.EndEdit();var a=new List<Scene>();foreach(DataGridViewRow row in grid.Rows){var x=row.Cells.Cast<DataGridViewCell>().Select(c=>Convert.ToString(c.Value)).ToArray();if(x.Any(t=>t.Length>0))a.Add(new Scene{Stage=x[0],Time=x[1],State=x[2],Choice=x[3],Alternative=x[4],Tag=x[5]});}return a;
 }
 void Write(List<Game> data){
  File.WriteAllText(Db+".tmp",Json.Serialize(data));
  if(dbBroken&&File.Exists(Db)){
   File.Copy(Db,Path.Combine(Data,"games-broken-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".json"));
   File.Replace(Db+".tmp",Db,null);
  }else if(File.Exists(Db))File.Replace(Db+".tmp",Db,Db+".bak");else File.Move(Db+".tmp",Db);
  dbBroken=false;games=data;RefreshList();
 }
 string video="",audio="";
 void SaveGame(){
  if(name.Text.Trim()==""){Tell("덱 이름을 입력하세요.");return;}
  var g=new Game{Name=name.Text.Trim(),Mode=mode.Text,Rank=(int)rank.Value,Date=date.Value.ToString("yyyy-MM-dd"),Notes=notes.Text,Goal=goal.Text,Video=video,Audio=audio,Scenes=ReadScenes()};
  var data=games.ToList();int at=data.IndexOf(current);if(at<0)data.Insert(0,g);else data[at]=g;Write(data);current=g;SelectCurrent();dirty=false;status.Text="저장 완료 · "+DateTime.Now.ToShortTimeString();
 }
 void DeleteGame(){if(games.Contains(current)&&Ask("이 경기 기록만 삭제할까요?")){Write(games.Where(g=>g!=current).ToList());dirty=false;NewGame();}}
 void MediaText(){video=current.Video;audio=current.Audio;ShowPaths();}
 void ShowPaths(){media.Text="영상   "+Path.GetFileName(video)+"     /     음성   "+Path.GetFileName(audio);}
 void Pick(bool v){using(var d=new OpenFileDialog{Filter=v?"Video|*.mp4;*.mkv;*.webm;*.mov;*.avi":"Audio|*.wav;*.mp3;*.m4a;*.aac;*.ogg"})if(d.ShowDialog()==DialogResult.OK){if(v)video=d.FileName;else audio=d.FileName;ShowPaths();Changed(null,null);}}
 void Play(string p){if(!File.Exists(p)){Tell("먼저 파일을 연결하세요.");return;}if(!new[]{".mp4",".webm",".mkv",".mov",".avi",".wav",".mp3",".m4a",".aac",".ogg"}.Contains(Path.GetExtension(p).ToLowerInvariant()))return;Process.Start(p);}
 void Train(){var a=games.SelectMany(g=>g.Scenes).Where(s=>s.State!="").ToList();if(a.Count==0){Tell("당시 상황을 작성하고 저장해 주세요.");return;}var x=a[new Random().Next(a.Count)];if(Ask(x.Stage+"  "+x.State+"\n\n어떻게 하시겠습니까? 생각한 뒤 예를 누르면 이전 판단이 표시됩니다."))Tell("당시 선택   "+x.Choice+"\n대안   "+x.Alternative);}
 void Prompt(){var a=ReadScenes();if(a.Count==0){Tell("장면을 먼저 입력하세요.");return;}Clipboard.SetText("롤체 사후 복기입니다. 각 시점까지의 정보만 보고 판단 근거, 대안과 중단 기준을 평가하고 다음 경기 과제 한 가지를 제안하세요. 정보가 부족하면 평가를 보류하세요.\r\n"+String.Join("\r\n",a.Select(x=>x.Stage+" / "+x.State+" / "+x.Choice)));status.Text="최종 등수를 제외한 메모를 복사했습니다. ChatGPT에 붙여 넣으세요.";}
 void Help(){Tell("먼저 열려 있는 창으로 10초 테스트 후 TFT 게임 창 자동 감지를 선택하고 녹화 시작을 누르세요. 종료 후 시간과 당시 상황을 입력하세요. 재생은 Windows 기본 플레이어로 열립니다.\n\n저장 단축키 Ctrl+S · 기록 위치 "+Data+"\n업데이트는 GitHub에서 내려받습니다. 녹화 파일은 이동하거나 전송하지 않습니다.");}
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
 class Target {
  public IntPtr H;public uint Pid;public string Title;public bool Game,Auto;
  public override string ToString(){return Title;}
 }
 delegate bool EnumCallback(IntPtr h,IntPtr arg);
 [DllImport("user32.dll")]static extern bool EnumWindows(EnumCallback cb,IntPtr arg);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 static bool Live(Target t){uint pid;return GetWindowThreadProcessId(t.H,out pid)!=0&&pid==t.Pid&&IsWindowVisible(t.H);}
 static List<Target> WindowsList(bool gameOnly){
  var items=new List<Target>();int own=Process.GetCurrentProcess().Id;
  EnumWindows(delegate(IntPtr h,IntPtr arg){
   try{
    uint pid;GetWindowThreadProcessId(h,out pid);if(pid==own||!IsWindowVisible(h)||IsIconic(h))return true;
    var cls=new StringBuilder(256);GetClassName(h,cls,256);
    var label=new StringBuilder(512);GetWindowText(h,label,512);
    if(label.Length==0&&cls.ToString()!="RiotWindowClass")return true;
    string proc="";try{using(var p=Process.GetProcessById((int)pid))proc=p.ProcessName;}catch{}
    bool game=proc.Equals("League of Legends",StringComparison.OrdinalIgnoreCase)||(cls.ToString()=="RiotWindowClass"&&label.ToString().IndexOf("League of Legends",StringComparison.OrdinalIgnoreCase)>=0);
    if(!gameOnly||game)items.Add(new Target{H=h,Pid=pid,Game=game,Title=(game?"[TFT 게임] ":"")+label.ToString()+"  ·  "+proc});
   }catch{}return true;
  },IntPtr.Zero);
  return items.OrderByDescending(t=>t.Game).ToList();
 }
 static bool VirtualMic(string name){
  string s=name.ToLowerInvariant();return new[]{"steam streaming","virtual","cable output","stereo mix","스테레오 믹스","voicemeeter"}.Any(x=>s.Contains(x));
 }
 static string Explain(string log){
  string s=log.ToLowerInvariant();
  if(s.Contains("no space left"))return "저장 공간이 부족합니다.";
  if(s.Contains("error opening output")||s.Contains("permission denied"))return "저장 경로와 쓰기 권한을 확인하세요.";
  if(s.Contains("error opening input file audio=")||s.Contains("could not find audio")||s.Contains("could not run graph")||s.Contains("audio capture pin"))return "마이크를 열지 못했습니다. 다른 마이크나 화면만 녹화로 테스트하세요.";
  if(s.Contains("d3d11")||s.Contains("gdigrab")||s.Contains("gfxcapture")||s.Contains("hwnd="))return "화면 입력 오류 가능성 · 게임 창을 복원하고 캡처 방식을 바꿔 보세요.";
  return "녹화 실패 · 오류 보기에서 상세 내용을 확인하세요.";
 }
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr hwnd,IntPtr dc,uint flags);
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr hwnd,out Rectangle rect);
 static Size ClientPixels(Target t){
  Rectangle r;if(!GetClientRect(t.H,out r)||r.Width<2||r.Height<2)throw new Exception("창 크기를 확인할 수 없습니다.");
  return r.Size;
 }
 static void DrawClient(Target t,Bitmap bmp){
  using(var g=Graphics.FromImage(bmp)){
   g.Clear(Color.Black);var dc=g.GetHdc();
   try{if(!PrintWindow(t.H,dc,3))throw new Exception("선택한 창이 호환 캡처를 지원하지 않습니다.");}
   finally{g.ReleaseHdc(dc);}
  }
 }
 static string RawInput(Size sz){
  return "-f rawvideo -pixel_format bgra -video_size "+sz.Width+"x"+sz.Height+" -framerate 15 -i pipe:0 ";
 }
 static void PumpWindow(Target t,Size sz,Process p,System.Threading.CancellationToken token){
  using(Stream pipe=p.StandardInput.BaseStream)
  using(var bmp=new Bitmap(sz.Width,sz.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
   byte[] buf=new byte[checked(sz.Width*sz.Height*4)];
   var tm=Stopwatch.StartNew();long frames=0;
   while(!token.IsCancellationRequested&&!p.HasExited){
    if(!Live(t)||IsIconic(t.H))break;
    DrawClient(t,bmp);
    var data=bmp.LockBits(new Rectangle(Point.Empty,sz),System.Drawing.Imaging.ImageLockMode.ReadOnly,bmp.PixelFormat);
    try{Marshal.Copy(data.Scan0,buf,0,buf.Length);}finally{bmp.UnlockBits(data);}
    do{pipe.Write(buf,0,buf.Length);frames++;}while(!token.IsCancellationRequested&&frames*1000/15<tm.ElapsedMilliseconds-66);
    long delay=frames*1000/15-tm.ElapsedMilliseconds;
    if(delay>0)token.WaitHandle.WaitOne((int)delay);
   }
  }
 }
 static string CaptureSource(Target t,Rectangle b){
  return "-f gdigrab -framerate 15 "+(t.H==IntPtr.Zero?"-offset_x 0 -offset_y 0 -video_size "+b.Width+"x"+b.Height+" -i desktop ":"-i hwnd="+t.H.ToInt64()+" ");
 }
 static string GfxArgs(Target t,string file,string sound,bool trial){
  if(t.H==IntPtr.Zero)throw new InvalidOperationException("창을 선택하세요.");
  string filter="gfxcapture=hwnd="+t.H.ToInt64()+":max_framerate=15:resize_mode=scale_aspect,hwdownload,format=bgra,setpts=PTS-STARTPTS,fps=15,scale=1280:720:force_original_aspect_ratio=decrease:force_divisible_by=2[outv]";
  string enc=Encode(file,false);
  return sound+"-filter_complex "+Q(filter)+" -map \"[outv]\" "+(sound.Length>0?"-map 0:a:0 -c:a aac -b:a 128k -shortest ":"-an ")+(trial?"-t 10 ":"")+enc.Substring(enc.IndexOf("-c:v",StringComparison.Ordinal));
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
  return names.Distinct().OrderBy(x=>VirtualMic(x)).ToList();
 }
 static string Encode(string file,bool mic){
  return " -map 0:v:0 "+(mic?"-map 1:a:0 -c:a aac -b:a 128k -shortest ":"-an ")+
  "-vf \"scale=1280:720:force_original_aspect_ratio=decrease:force_divisible_by=2\" -c:v libx264 -preset ultrafast -threads 3 -pix_fmt yuv420p -crf 23 -maxrate 4000k -bufsize 8000k -g 30 -movflags +frag_keyframe+empty_moov -n "+Q(file);
 }
 static void TestEncode(string folder){
  var target=new Target{H=new IntPtr(12345)};
  if(CaptureSource(target,Rectangle.Empty).Contains("desktop")||!CaptureSource(target,Rectangle.Empty).Contains("hwnd=12345")||!GfxArgs(target,"test.mp4","",true).Contains("hwnd=12345")||!VirtualMic("Steam Streaming Microphone"))throw new Exception("Capture selection");
  using(var window=new Form{Text="Capture test",ClientSize=new Size(640,360)}){
   window.Show();window.Refresh();
   target.H=window.Handle;
   window.BackColor=Color.Lime;window.Refresh();
   using(var cover=new Form{StartPosition=FormStartPosition.Manual,Bounds=window.Bounds,BackColor=Color.Red}){
    cover.Show();cover.Refresh();Application.DoEvents();
    using(var bmp=new Bitmap(640,360)){
     DrawClient(target,bmp);var pixel=bmp.GetPixel(320,180);
     if(pixel.G<180||pixel.R>50)throw new Exception("Occluded window test "+pixel);
    }
   }
   var probeFile=Path.Combine(folder,"window.mp4");
   using(var capture=Process.Start(FF("-v error "+CaptureSource(target,Rectangle.Empty)+"-f lavfi -i sine=frequency=400 -t 1 "+Encode(probeFile,true)))){
    var errors=capture.StandardError.ReadToEndAsync();
    if(!capture.WaitForExit(12000)){capture.Kill();throw new Exception("Window timed out");}
    if(capture.ExitCode!=0||new FileInfo(probeFile).Length<512)throw new Exception("Window test "+errors.Result);
   }
  }
  var pipeFile=Path.Combine(folder,"pipe.mp4");var pipeSize=new Size(320,180);
  using(var p=Process.Start(FF("-v error "+RawInput(pipeSize)+"-re -f lavfi -i sine=frequency=400 "+Encode(pipeFile,true)))){
   var errors=p.StandardError.ReadToEndAsync();var frame=new byte[pipeSize.Width*pipeSize.Height*4];
   using(Stream pipe=p.StandardInput.BaseStream)for(int i=0;i<30;i++)pipe.Write(frame,0,frame.Length);
   if(!p.WaitForExit(8000)){p.Kill();throw new Exception("Pipe recording did not stop with live audio");}
   if(p.ExitCode!=0||new FileInfo(pipeFile).Length<1024)throw new Exception("Pipe test "+errors.Result);
  }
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
   using(var w=new Form{AutoScaleMode=AutoScaleMode.None,Text="TFT Review Lab · 녹화실",StartPosition=FormStartPosition.CenterScreen,Font=Font,BackColor=ink,ForeColor=Color.White,ClientSize=new Size(D(710),D(495)),FormBorderStyle=FormBorderStyle.FixedSingle,MaximizeBox=false}){
    var title=new Label{Text="녹화 대상과 마이크",Font=new Font(Font.FontFamily,D(21),FontStyle.Bold,GraphicsUnit.Pixel),AutoSize=true,Left=D(24),Top=D(20)};
    var hint=new Label{Text="자동 감지는 로비를 제외하고 실제 게임 창이 열릴 때까지 기다립니다.\n창 전용 캡처는 대상 창을 최소화하지 마세요. 전체 화면은 알림도 녹화됩니다.",Left=D(25),Top=D(68),Width=D(635),Height=D(54)};
    var source=new ComboBox{Left=D(25),Top=D(126),Width=D(650),DropDownStyle=ComboBoxStyle.DropDownList};
    var compat=new CheckBox{Left=D(25),Top=D(162),Width=D(640),Height=D(32),Text="창 전용 호환 모드 · 기본 방식이 실패할 때만 사용하세요"};
    var input=new ComboBox{Left=D(25),Top=D(205),Width=D(650),DropDownStyle=ComboBoxStyle.DropDownList};
    var report=new Label{Left=D(25),Top=D(248),Width=D(650),Height=D(82),ForeColor=lav,Text="마이크 확인 중"};
    var buttons=Row(w,336,55);var more=Row(w,398,72);
    var test=Btn("10초 테스트",delegate{});var start=Btn("● 녹화 시작",delegate{});var stop=Btn("■ 녹화 종료",delegate{});
    start.BackColor=lav;start.ForeColor=ink;stop.BackColor=Color.FromArgb(155,49,72);stop.ForeColor=Color.White;
    string last="",match="",reason="";bool working=false,ending=false;
    var play=Btn("다시 듣기 · 보기",()=>Play(last));var attach=Btn("이 경기 복기",()=>w.Close());
    string errfile=Path.Combine(dir,"recording-error.txt");
    var errors=Btn("오류 보기",()=>{if(File.Exists(errfile))Process.Start("notepad.exe",Q(errfile));else Tell("아직 저장된 오류가 없습니다.");});
    var refresh=Btn("목록 새로고침",delegate{});
    buttons.Controls.AddRange(new Control[]{test,start,stop,play});
    more.Controls.AddRange(new Control[]{attach,Btn("녹화 폴더",()=>Process.Start(dir)),refresh,Btn("소리 설정",()=>Process.Start("ms-settings:sound")),errors});
    w.Controls.AddRange(new Control[]{title,hint,source,compat,input,report});
    bool waiting=false;
    Action sync=delegate{var t=source.SelectedItem as Target;compat.Enabled=!working&&t!=null&&(t.Auto||t.H!=IntPtr.Zero);};
    source.SelectedIndexChanged+=delegate{sync();};
    input.SelectedIndexChanged+=delegate{if(VirtualMic(input.Text))report.Text="가상 입력입니다. 노트북에서 말할 경우 내장 마이크를 권장합니다.";};
    Action<bool> running=on=>{working=on;source.Enabled=!on;sync();start.Enabled=test.Enabled=!on&&input.SelectedIndex>=0;input.Enabled=refresh.Enabled=!on;play.Enabled=!on&&File.Exists(last);attach.Enabled=!on&&File.Exists(match);stop.Enabled=false;};
    w.FormClosing+=(s,e)=>{if(working){e.Cancel=true;report.Text="녹화 중이면 먼저 녹화 종료를 누르세요. 준비 중이면 잠시 기다려 주세요.";}};
    Action init=async delegate{
     running(true);var prev=source.SelectedItem as Target;string oldMic=input.Text;input.Items.Clear();source.Items.Clear();
     source.Items.Add(new Target{Auto=true,Title="TFT 게임 창 자동 감지 · 로비 제외"});
     source.Items.Add(new Target{Title="주 모니터 전체 화면"});
     foreach(var win in WindowsList(false))source.Items.Add(win);
     source.SelectedIndex=0;
     if(prev!=null)foreach(Target item in source.Items)if(item.H==prev.H&&item.Pid==prev.Pid&&item.Auto==prev.Auto)source.SelectedItem=item;
     try{
      await Prepare(report);
      var names=await Task.Run(()=>Inputs());
      foreach(string n in names)input.Items.Add(n);
      input.Items.Add("화면만 녹화 · 마이크 제외");input.SelectedIndex=names.Count>0&&VirtualMic(names[0])?names.Count:0;
      if(input.Items.Contains(oldMic))input.SelectedItem=oldMic;
      report.Text=input.SelectedIndex==names.Count?"일반 마이크를 찾지 못해 화면만 선택했습니다. 필요한 입력 장치를 직접 선택하세요.":"게임 실행 전 테스트하려면 주 모니터 또는 열려 있는 창을 선택하세요.";
     }catch(Exception e){report.Text=e.Message+" · 목록 새로고침으로 재시도";}
     finally{running(false);}
    };
    refresh.Click+=delegate{init();};w.Shown+=delegate{init();};
    System.Threading.CancellationTokenSource pipeStop=null;Task writer=null;double stopAt=0;Stopwatch sw=null;Process rec=null;
    Action quit=delegate{if(waiting){ending=true;return;}if(rec==null||ending)return;ending=true;stopAt=sw==null?0:sw.Elapsed.TotalSeconds;stop.Enabled=false;report.Text="녹화 파일 저장 중";if(pipeStop!=null){pipeStop.Cancel();return;}try{rec.StandardInput.WriteLine("q");rec.StandardInput.Flush();}catch{}};
    stop.Click+=delegate{quit();};
    Func<bool,Task> run=async trial=>{
     running(true);ending=false;reason="";var log=new StringBuilder();
     string file=Path.Combine(dir,(trial?"Test-":"TFT-")+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".mp4");
     try{
      bool mic=input.SelectedIndex<input.Items.Count-1;
      if(!mic&&!Ask("마이크 없이 화면만 녹화할까요?"))return;
      var drive=new DriveInfo(Path.GetPathRoot(dir));if(drive.AvailableFreeSpace<(trial?150L:2500L)*1024*1024)throw new Exception("저장 공간을 확보하세요.");
      Target t=(Target)source.SelectedItem;
      if(t.Auto){
       waiting=true;stop.Enabled=true;stop.Text="대기 취소";report.Text="게임 창 대기 중 · 매칭을 진행하세요. 아직 화면과 음성을 녹화하지 않습니다.";
       do{t=WindowsList(true).FirstOrDefault();if(t==null)await Task.Delay(900);}while(t==null&&!ending);
       waiting=false;stop.Text="■ 녹화 종료";
       if(ending){report.Text="대기를 취소했습니다.";return;}
      }
      if(t.H==IntPtr.Zero&&!Ask("주 모니터 전체를 녹화하면 다른 앱과 알림도 보입니다. 계속할까요?"))return;
      if(t.H!=IntPtr.Zero&&(!Live(t)||IsIconic(t.H)))throw new Exception("창을 복원하고 목록 새로고침 후 다시 선택하세요.");
      string micOpt=mic?"-f dshow -i "+Q("audio="+input.Text)+" ":"";
      bool useGfx=t.H!=IntPtr.Zero&&!compat.Checked;
      bool usePipe=t.H!=IntPtr.Zero&&!useGfx;
      var sz=usePipe?ClientPixels(t):Size.Empty;
      string opt="-loglevel warning -nostats "+(useGfx?GfxArgs(t,file,micOpt,trial):(usePipe?RawInput(sz):CaptureSource(t,Screen.PrimaryScreen.Bounds))+micOpt+(trial?"-t 10 ":"")+Encode(file,mic));
      rec=new Process{StartInfo=FF(opt)};
      rec.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)lock(log){if(log.Length>10000)log.Clear();log.AppendLine(e.Data);}};
      rec.Start();rec.BeginErrorReadLine();stop.Enabled=true;sw=Stopwatch.StartNew();
      if(usePipe){
       pipeStop=new System.Threading.CancellationTokenSource();var token=pipeStop.Token;var localRec=rec;
       writer=Task.Run(()=>{try{PumpWindow(t,sz,localRec,token);}catch(IOException){}catch(Exception ex){lock(log)log.AppendLine(ex.Message);}});
      }
      string method=useGfx?"창 전용":t.H==IntPtr.Zero?"전체 화면":"호환 모드";report.Text=method+" · 녹화 시작 중";var done=Task.Run(()=>rec.WaitForExit());
      while(!done.IsCompleted){
       await Task.WhenAny(done,Task.Delay(500));
       if(done.IsCompleted)continue;
       if(trial&&!ending&&sw.Elapsed.TotalSeconds>17){quit();continue;}
       if(ending){if(sw.Elapsed.TotalSeconds>stopAt+10){rec.Kill();}continue;}
       if(t.H!=IntPtr.Zero&&!Live(t)){reason="대상 창이 닫혀 자동으로 종료했습니다.";quit();continue;}
       var f=new FileInfo(file);long size=f.Exists?f.Length:0;
       if(size<4096&&sw.Elapsed.TotalSeconds>18){lock(log)log.AppendLine("Timeout: no output. Check microphone and window.");quit();continue;}
       report.Text=method+" · "+(trial?"10초 테스트":"녹화 중")+"   "+sw.Elapsed.ToString(@"hh\:mm\:ss")+"   ·   "+(size/1048576.0).ToString("0.0")+" MB"+(mic?"   ·   마이크 포함":"   ·   화면만");
       w.Text="● "+report.Text;
       if(drive.AvailableFreeSpace<100L*1024*1024){reason="저장 공간이 부족해 자동으로 종료했습니다.";quit();}
      }
      await done;
      if(pipeStop!=null)pipeStop.Cancel();
      double length=sw.Elapsed.TotalSeconds;
      if(!trial&&!ending)reason=t.H!=IntPtr.Zero&&!Live(t)?"대상 창이 닫혀 자동으로 종료했습니다.":t.H!=IntPtr.Zero&&IsIconic(t.H)?"대상 창이 최소화되어 녹화가 끝났습니다.":"녹화가 예상보다 일찍 끝났습니다. 마이크 연결과 오류 보기를 확인하세요.";
      bool usable=Usable(rec.ExitCode,File.Exists(file)?new FileInfo(file).Length:0,length,trial);
      if(usable&&rec.ExitCode!=0)reason=(reason+" 비정상 종료되어 끝부분이 빠졌을 수 있습니다. 영상을 확인하세요.").Trim();
      if(!usable||rec.ExitCode!=0||(!trial&&!ending)){
       string details;lock(log)details=log.ToString();
       File.WriteAllText(errfile,DateTime.Now+" · "+Ver+" · "+(useGfx?"Windows 캡처":t.H==IntPtr.Zero?"주 모니터":"창 호환 모드")+" · "+input.Text+" · exit "+rec.ExitCode+" · "+reason+Environment.NewLine+details);
       string lastError=details.Split('\n').Where(x=>x.Trim().Length>0).LastOrDefault()??"";
       if(!usable)throw new Exception(Explain(details)+"\n"+lastError.Substring(0,Math.Min(75,lastError.Length))+" · 오류 보기");
      }
      last=file;
      if(!trial)match=file;
      report.Text=method+" · "+(trial?"테스트 저장 완료 · 화면과 목소리를 확인하세요.":"저장 완료 · "+TimeSpan.FromSeconds(length).ToString(@"hh\:mm\:ss")+" · "+Path.GetFileName(file)+(reason==""?"":"\n"+reason));
      if(trial)Play(file);
     }catch(Exception ex){report.Text=ex.Message;}
     finally{if(pipeStop!=null){pipeStop.Cancel();if(writer!=null&&writer.IsCompleted)pipeStop.Dispose();pipeStop=null;writer=null;}waiting=false;stop.Text="■ 녹화 종료";if(rec!=null){try{if(!rec.HasExited){if(rec.StartInfo.Arguments.Contains("pipe:0"))awaitClose(rec);else{quit();awaitClose(rec);}}}catch{}rec.Dispose();rec=null;}w.Text="TFT Review Lab · 녹화실";running(false);}
    };
    start.Click+=async delegate{await run(false);};test.Click+=async delegate{await run(true);};
    w.ShowDialog(this);
    if(File.Exists(match)){LoadGame(new Game{Date=DateTime.Today.ToString("yyyy-MM-dd"),Video=match});name.Text="TFT "+DateTime.Now.ToString("HH:mm");status.Text="녹화본 연결 완료 · 덱과 등수를 입력하고 경기 저장을 누르세요.";}
   }
  }finally{busy=false;}
 }
 static bool Usable(int exit,long size,double seconds,bool trial){
  return exit==0?size>=4096:!trial&&seconds>=15&&size>=102400;
 }
 static void awaitClose(Process p){if(!p.WaitForExit(8000))p.Kill();}
 class Bundle {
  public string PathName;
  public int Frames;
  public bool Sound;
 }
 static string ConvertReport(string args,System.Threading.CancellationToken cancel,Action<string> line){
  using(var p=new Process{StartInfo=FF("-nostdin -nostats "+args)}){
   var log=new StringBuilder();
   p.Start();
   using(cancel.Register(delegate{try{if(!p.HasExited)p.Kill();}catch{}})){
    string row;
    while((row=p.StandardError.ReadLine())!=null){
     if(log.Length>16000)log.Remove(0,8000);
     log.AppendLine(row);line(row);
    }
    p.WaitForExit();cancel.ThrowIfCancellationRequested();
    if(p.ExitCode!=0){var msg=log.ToString();throw new Exception("자료 추출 실패 · "+msg.Substring(Math.Max(0,msg.Length-420)));}
   }
   return log.ToString();
  }
 }
 static Bundle MakeBundle(string src,string output,int gap,bool sound,string review,System.Threading.CancellationToken token,Action<string> progress){
  string id=Guid.NewGuid().ToString("N"),dir=Path.Combine(output,".work-"+id),part=Path.Combine(output,id+".part");
  Directory.CreateDirectory(dir);
  try{
   var times=new List<double>();bool hasAudio=false;
   var pattern=Path.Combine(dir,"frame-%04d.jpg").Replace("%04d.jpg","@NUM@").Replace("%","%%").Replace("@NUM@","%04d.jpg");
   var regex=new System.Text.RegularExpressions.Regex(@"pts_time:\s*([-+0-9.eE]+)");
   ConvertReport("-loglevel info -threads 3 -i "+Q(src)+" -map 0:v:0 -an -vf "+Q("setpts=PTS-STARTPTS,select='isnan(prev_selected_t)+gt(floor(t/"+gap+"),floor(prev_selected_t/"+gap+"))',showinfo,scale='min(1280,iw)':-2")+" -fps_mode vfr -map_metadata -1 -q:v 4 -start_number 1 "+Q(pattern),token,delegate(string line){
    if(line.Contains("Stream #0:")&&line.Contains("Audio:"))hasAudio=true;
    if(!line.Contains("Parsed_showinfo"))return;
    var match=regex.Match(line);double t;
    if(match.Success&&double.TryParse(match.Groups[1].Value,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out t)){
     times.Add(t);if(times.Count%3==1)progress("화면 추출 중 · "+TimeSpan.FromSeconds(t).ToString(@"hh\:mm\:ss")+" · "+times.Count+"장");
    }
   });
   var frames=Directory.GetFiles(dir,"frame-*.jpg").OrderBy(f=>f,StringComparer.Ordinal).ToArray();
   if(frames.Length==0||frames.Length!=times.Count)throw new Exception("화면과 시간표가 일치하지 않습니다. 원본 재생을 확인하세요.");
   var csv=new StringBuilder("image,video_time,seconds\r\n");
   for(int i=0;i<times.Count;i++)csv.AppendLine(Path.GetFileName(frames[i])+","+TimeSpan.FromSeconds(times[i]).ToString(@"hh\:mm\:ss\.fff")+","+times[i].ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
   File.WriteAllText(Path.Combine(dir,"timeline.csv"),csv.ToString(),Encoding.UTF8);
   if(review!=null)File.WriteAllText(Path.Combine(dir,"review.txt"),review,Encoding.UTF8);
   if(sound&&hasAudio){
    progress("녹화본의 첫 오디오 트랙 압축 중");
    ConvertReport("-v error -i "+Q(src)+" -map 0:a:0 -vn -map_metadata -1 -ac 1 -ar 16000 -c:a aac -b:a 48k "+Q(Path.Combine(dir,"voice.m4a")),token,delegate(string row){});
   }
   progress("ZIP 파일 생성 중");token.ThrowIfCancellationRequested();
   using(var z=System.IO.Compression.ZipFile.Open(part,System.IO.Compression.ZipArchiveMode.Create)){
    foreach(string f in Directory.GetFiles(dir)){
     token.ThrowIfCancellationRequested();
     System.IO.Compression.ZipFileExtensions.CreateEntryFromFile(z,f,Path.GetFileName(f),System.IO.Compression.CompressionLevel.Fastest);
    }
   }
   using(var z=System.IO.Compression.ZipFile.OpenRead(part)){
    if(z.Entries.Count!=frames.Length+1+(sound&&hasAudio?1:0)+(review!=null?1:0)||z.Entries.Any(e=>e.Length==0))throw new Exception("ZIP 확인 실패");
   }
   token.ThrowIfCancellationRequested();
   string final=Path.Combine(output,"TFT-Review-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+id.Substring(0,5)+".zip");
   File.Move(part,final);
   return new Bundle{PathName=final,Frames=frames.Length,Sound=sound&&hasAudio};
  }finally{
   if(File.Exists(part))File.Delete(part);
   if(Directory.Exists(dir))Directory.Delete(dir,true);
  }
 }
 string ReviewText(){
  var b=new StringBuilder();
  b.AppendLine("덱: "+name.Text.Trim());b.AppendLine("등수: "+(int)rank.Value);b.AppendLine("날짜: "+date.Value.ToString("yyyy-MM-dd"));b.AppendLine("운영: "+mode.Text);b.AppendLine("다음 경기 과제: "+goal.Text);
  b.AppendLine().AppendLine("장면 (단계 | 시간 | 당시 상황 | 선택과 이유 | 대안 | 태그)");
  foreach(var s in ReadScenes())b.AppendLine(String.Join(" | ",new[]{s.Stage,s.Time,s.State,s.Choice,s.Alternative,s.Tag}));
  b.AppendLine().AppendLine("노트").AppendLine(notes.Text);
  return b.ToString();
 }
 void ExportReview(){
  if(busy)return;
  string src=video;
  if(!File.Exists(src)){Tell("경기 기록을 선택하거나 영상 연결로 MP4를 먼저 열어 주세요.");return;}
  busy=true;
  try{
   using(var d=new Form{Text="분석 자료 만들기",AutoScaleMode=AutoScaleMode.None,ClientSize=new Size(D(610),D(332)),StartPosition=FormStartPosition.CenterParent,Font=Font,BackColor=ink,ForeColor=Color.White,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
    var desc=new Label{Text=Path.GetFileName(src),AutoEllipsis=true,Left=D(22),Top=D(18),Width=D(565),Height=D(30),ForeColor=lav};
    var gap=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Left=D(22),Top=D(58),Width=D(230)};
    gap.Items.AddRange(new object[]{"5초 간격 · 상세","10초 간격 · 기본","20초 간격 · 간편"});gap.SelectedIndex=1;
    var voice=new CheckBox{Text="영상 속 음성 포함",Left=D(277),Top=D(46),Width=D(300),Height=D(30)};
    var memo=new CheckBox{Text="덱 · 등수 · 복기 기록 포함",Left=D(277),Top=D(76),Width=D(300),Height=D(30)};
    var info=new Label{Text="화면과 시간표를 PC에만 저장합니다. 외부에 전송하지 않습니다.\n공유 전 화면 속 닉네임과 대화 내용을 확인하세요.",Left=D(22),Top=D(109),Width=D(565),Height=D(62)};
    var result=new Label{Left=D(22),Top=D(177),Width=D(560),Height=D(72),ForeColor=lav,Text="원본은 유지되며 별도로 연결한 음성 파일은 포함되지 않습니다."};
    var row=Row(d,260,60);var make=Btn("ZIP 만들기",delegate{});var close=Btn("닫기",delegate{});
    var output=Path.Combine(Recordings(),"Exports");
    var open=Btn("저장 폴더 열기",()=>{Directory.CreateDirectory(output);Process.Start(output);});
    row.Controls.AddRange(new Control[]{make,close,open});d.Controls.AddRange(new Control[]{desc,gap,voice,memo,info,result});
    System.Threading.CancellationTokenSource job=null;
    d.FormClosing+=(s,e)=>{if(job!=null){job.Cancel();e.Cancel=true;}};
    close.Click+=delegate{if(job!=null)job.Cancel();else d.Close();};
    make.Click+=async delegate{
     if(job!=null)return;
     job=new System.Threading.CancellationTokenSource();var token=job.Token;
     int seconds=new[]{5,10,20}[gap.SelectedIndex];bool audioOn=voice.Checked;string review=memo.Checked?ReviewText():null;
     make.Enabled=gap.Enabled=voice.Enabled=memo.Enabled=false;close.Text="취소";
     try{
      result.Text="원본 확인 중";Directory.CreateDirectory(output);await Prepare(result);token.ThrowIfCancellationRequested();
      var data=await Task.Run(()=>MakeBundle(src,output,seconds,audioOn,review,token,t=>d.BeginInvoke(new Action(()=>result.Text=t))));
      result.Text="완료 · "+data.Frames+"장 · "+(data.Sound?"음성 포함":audioOn?"오디오 트랙 없음":"음성 제외")+" · "+(new FileInfo(data.PathName).Length/1048576.0).ToString("0.0")+" MB\n"+Path.GetFileName(data.PathName);
     }catch(OperationCanceledException){result.Text="취소했습니다. 원본은 그대로 유지됩니다.";}
     catch(Exception ex){result.Text="추출 실패";Tell(ex.Message);}
     finally{job.Dispose();job=null;make.Enabled=voice.Enabled=memo.Enabled=gap.Enabled=true;close.Text="닫기";}
    };
    d.ShowDialog(this);
   }
  }finally{busy=false;}
 }
}
