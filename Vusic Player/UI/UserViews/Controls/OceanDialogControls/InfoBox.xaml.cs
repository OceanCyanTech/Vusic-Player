using FlyleafLib.MediaPlayer;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Vusic_Player.Configuration;
using Vusic_Player.Configuration.Helper.FileSystem;
using Vusic_Player.Configuration.Helper.UI;
using Vusic_Player.Configuration.Helper.VideoProperties;
using Vusic_Player.Configuration.Playback;
using FileInfo = Vusic_Player.Configuration.Helper.FileInfo;




namespace Vusic_Player.UI.UserViews.Controls.OceanDialogControls
{
    public sealed partial class InfoBox : UserControl
    {
        public MediaPlaybackController media => MediaPlaybackController.Instance;
        public InfoBox()
        {
            InitializeComponent();
            PlayerService.CheckProcesses += PlayerService_CheckProcesses;
            FileInfo.ErrorShow -= FileInfo_ErrorShow;
            FileInfo.ErrorShow += FileInfo_ErrorShow;
        }

        private void FileInfo_ErrorShow()
        {
            ifbError.IsOpen = true;
            ifbError.Message = FileInfo.HighlightError;
            ifbError.Title = FileInfo.HighlightErrorTitle;
            ifbError.Severity = InfoBarSeverity.Error;
        }
        
        public void ScrollIntoView()
        {
            ifbError.IsOpen = false;
            if(ExtensionVerifier.FileTypeExtension(media.FilePath) == ExtensionVerifier.FileTypeEnum.Video)
            {
                selBarVideo.IsSelected = true;
            }
            else
            {
                selBarAudio.IsSelected = true;
            }
            stkMain.StartBringIntoView(new BringIntoViewOptions()
            {
                AnimationDesired = true,
                VerticalAlignmentRatio = 0
            });
        }
        private async void PlayerService_CheckProcesses()
        {
            if (PlayerService.FileRenameIssue == true)
            {
                ifbError.Title = "Rename Error";
                ifbError.Message = $"File with the name '{media.FileName}' already exists. Try again with a different name.";
                ifbError.Severity = InfoBarSeverity.Error;
                ifbError.IsOpen = true;
                ifbError.StartBringIntoView(new BringIntoViewOptions()
                {
                    AnimationDesired = true,
                    VerticalAlignmentRatio = 0 // 0 means scroll until it's at the very top
                });
            }
            else
            {
                var list = PlayerService.processlocklist;
                ifbError.Title = "Error";
                if (list == null)
                {
                    return;
                }

                var processNames = string.Join(", ", list.Select(p => p.ProcessName));

                ifbError.Message = $"Cannot save changes because the file is in use by: {processNames}.";
                ifbError.Severity = InfoBarSeverity.Error;
                ifbError.IsOpen = true;
                ifbError.StartBringIntoView(new BringIntoViewOptions()
                {
                    AnimationDesired = true,
                    VerticalAlignmentRatio = 0 // 0 means scroll until it's at the very top
                });
            }
        }

        private void Masterplayer_PlaybackStopped(object? sender, PlaybackStoppedArgs e)
        {
            Debug.WriteLine("PLAYBACKSTOPPED FOR A SECOND");
            //var tfile = TagLib.File.Create(PlayerService.CurrentPlayingPath);
            //tfile.Tag.Genres = [media.Genre];
            //tfile.Save();
        }



        private void Masterplayer_OpenCompleted(object? sender, FlyleafLib.MediaPlayer.OpenCompletedArgs e)
        {
            Debug.WriteLine("Successfully restored");
        }

        private async void btnChangeAlbumArt_Click(object sender, RoutedEventArgs e)
        {
            var getvideoinfo = await VideoMetadata.GetVideoMetadata(PlayerService.CurrentPlayingPath);
            Debug.WriteLine("VIDEO METADATA: " + getvideoinfo.Codec + " " + getvideoinfo.Height + " x" + getvideoinfo.Width + " " + getvideoinfo.DisplayResolution + " " + getvideoinfo.FrameRate + " ");
            if (App.OceanDialogInstance != null)
            {
                var image = await FilePickers.MediaPicker.PickSingleImageFileAsync(App.OceanDialogInstance, "Choose Image");
                if (image == null) return;
                media.AlbumArtFile = image.Path;
                albumArt.Source = new BitmapImage(new Uri(image.Path));
            }
        }

        private void HyperlinkButton_Click(object sender, RoutedEventArgs e)
        {
            if (File.Exists(media.FilePath))
            {
                Process.Start("explorer.exe", $"/select,\"{media.FilePath}\"");
            }
        }

        private void mnftOpenFileLoc_Click(object sender, RoutedEventArgs e)
        {
            if (File.Exists(media.FilePath))
            {
                Process.Start("explorer.exe", $"/select,\"{media.FilePath}\"");
            }
        }

        private async void mnftCopyPath_Click(object sender, RoutedEventArgs e)
        {
            if (File.Exists(media.FilePath))
            {
                CopyToClipboard.CopyStringToClipboard(media.FilePath);
                ttFilePath.IsOpen = true;
                await Task.Delay(2000);
                ttFilePath.IsOpen = false;
            }
        }

        private void SelectorBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
        {
            if(sender is SelectorBar selBar)
            {
                if(selBar.SelectedItem == selBarAudio)
                {
                    media.AudioMetadataVisibilityFileInfo = Visibility.Visible;
                    media.VideoMetadataVisibilityFileInfo = Visibility.Collapsed;
                }
                else
                {
                    media.AudioMetadataVisibilityFileInfo = Visibility.Collapsed;
                    media.VideoMetadataVisibilityFileInfo = Visibility.Visible;
                }
            }
        }
    }
}
