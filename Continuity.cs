using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Diagnostics;
using System.Windows.Threading;
using Windows.Media.Control;

partial class Island{
    Window board;
    Action refreshBoard;
    void OpenBoard(){
        if(privacy||data.LockCopies&&!verified)return;
        if(board!=null){board.Activate();return;}
        var content=new StackPanel{Margin=new Thickness(16)};
        var bar=Row();content.Children.Add(bar);
        var search=Input(clipQuery,332);bar.Children.Add(search);
        var count=Label("",12,mint,110);bar.Children.Add(count);
        var list=new StackPanel();var scroll=Scroll(list);scroll.Height=340;content.Children.Add(scroll);
        HintName(search,"Enter to paste   ·   Esc to close");var hint=Label("",12,subInk);
        content.Children.Add(hint);
        board=new Window{Width=494,Height=484,Title="Nimi   ·   Copies",Topmost=true,ShowInTaskbar=false,WindowStyle=WindowStyle.ToolWindow,
            WindowStartupLocation=WindowStartupLocation.CenterScreen,ResizeMode=ResizeMode.NoResize,Background=panelInk,Content=content};
        int selected=0;Clip[] results=null;
        refreshBoard=()=>{
            list.Children.Clear();Prune();
            results=data.Clips.Where(c=>MatchesClip(c,search.Text)).OrderByDescending(c=>c.Pin).ToArray();
            selected=Math.Max(0,Math.Min(selected,results.Length-1));count.Text=results.Length+" copies";
            foreach(var item in results){
                var c=item;var row=Row();row.Margin=new Thickness(0,6,0,0);list.Children.Add(row);
                var b=Btn(row,c.Text.Replace('\n',' '),()=>CopyClip(c,false,0,hint),false,281);
                if(c==results[selected])b.Background=Paint("#254339");

                RichRow(b,c,260);MarkPinned(b,c);
                CopyTools(row,c,refreshBoard,hint);
            }
        };
        search.TextChanged+=delegate{selected=0;clipQuery=search.Text;clipUntil=DateTime.UtcNow.AddMinutes(2);refreshBoard();};
        board.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Escape){board.Close();e.Handled=true;return;}
            if(results.Length==0)return;
            if(e.Key==Key.Enter){var c=results[selected];board.Close();CopyClip(c,true);e.Handled=true;return;}
            if(e.Key==Key.Up||e.Key==Key.Down){
                selected+=e.Key==Key.Up?-1:1;refreshBoard();((FrameworkElement)list.Children[selected]).BringIntoView();e.Handled=true;
            }
        };
        board.SourceInitialized+=delegate{BackgroundWindow(board);};
        board.Closed+=delegate{board=null;refreshBoard=null;if(data.LockCopies)clipQuery="";};
        var currentBoard=board;bool closing=false;
        board.Closing+=delegate{closing=true;};
        board.Deactivated+=delegate{if(!closing&&board==currentBoard)currentBoard.Close();};
        refreshBoard();Collapse();board.Show();board.Activate();search.Focus();
    }
    bool IsWeb(string id){return System.Text.RegularExpressions.Regex.IsMatch(id??"","chrome|edge|firefox|opera|brave|vivaldi",System.Text.RegularExpressions.RegexOptions.IgnoreCase);}
    GlobalSystemMediaTransportControlsSession ActivePlayer(){
        var current=manager.GetCurrentSession();
        var wanted=players.FirstOrDefault(p=>p.SourceAppUserModelId==data.Player);
        if(wanted!=null)return wanted;
        if(data.PreferApps&&(current==null||IsWeb(current.SourceAppUserModelId))){
            foreach(var p in players)try{
                if(!IsWeb(p.SourceAppUserModelId)&&p.GetPlaybackInfo().PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)return p;
            }catch{}
        }
        return current;
    }
    void ShowPlayer(){
        if(session!=null){
            string id=session.SourceAppUserModelId;
            foreach(var proc in Process.GetProcesses()){
                using(proc)try{
                    if(proc.MainWindowHandle==IntPtr.Zero||proc.Id==Process.GetCurrentProcess().Id)continue;
                    if(!string.Equals(Path.GetFileNameWithoutExtension(id),proc.ProcessName,StringComparison.OrdinalIgnoreCase)&&
                       !(proc.ProcessName.Equals("Spotify",StringComparison.OrdinalIgnoreCase)&&id.StartsWith("SpotifyAB.",StringComparison.OrdinalIgnoreCase)))continue;
                    var h=proc.MainWindowHandle;if(IsIconic(h))ShowWindowAsync(h,9);SetForegroundWindow(h);return;
                }catch{}
            }
        }
        ChoosePlayer();
    }
    readonly DispatcherTimer progressTick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};
    double playbackAt,playbackPosition;
    void FollowTrack(){
        if(!expanded||tab!=0||!playing||!reusableMusic||seek==null||privacy||suppressed||seeking||!seek.IsVisible){progressTick.Stop();return;}
        seek.SetLevel(playbackPosition+Math.Min(1.5,clock.Elapsed.TotalSeconds-playbackAt));
    }
    void RememberDestination(int id){data.Destination=id;Changed();}
    void RetryLast(){
        if(!HasRetry()){Render();return;}
        var files=retryPaths;
        if(lastShare=="Quick Share")Android(files);else if(lastShare!=null)ShareFiles(files);else RetryMenu();
    }
    bool InSubpanel(){return body.Children.Count>0&&body.Children[0]!=mainControl;}
    UIElement mainControl;
    void PanelKeys(object sender,KeyEventArgs e){
        if(e.Key==Key.Space&&tab==3&&shelfList!=null&&shelfList.IsVisible&&chosen.Count>0){
            PreviewFile(SelectedFiles()[0]);e.Handled=true;
        }
        if(e.Key==Key.Escape){if(InSubpanel())Render();else CloseByButton();e.Handled=true;}
        if(e.Key==Key.Tab&&Keyboard.Modifiers.HasFlag(ModifierKeys.Control)&&!privacy){
            var order=VisibleTabs();int i=Array.IndexOf(order,tab);
            SelectTab(order[(i+order.Length+(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?-1:1))%order.Length]);e.Handled=true;
        }
    }
}
