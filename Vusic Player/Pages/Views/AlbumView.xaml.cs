// Copyright © OceanCyan Tech 2026 - Vusic Player Version 1.0.8.0 (Build 241126) . All Rights Reserved.
// Licensed under the GNU License. See LICENSE in the project root.

#region Namespaces
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Vusic_Player.Configuration.AppConfig;
using Vusic_Player.Configuration.ClassModels;
using Vusic_Player.Configuration.Helper.AudioProperties;
using Vusic_Player.Configuration.Helper.FileSystem;
using Vusic_Player.Configuration.Helper.UI.Customization;
using Vusic_Player.Configuration.Internet;
using Vusic_Player.Configuration.Playback;
using Vusic_Player.Configuration.UserSettings;
using Vusic_Player.UI.Dialogs.OceanDialogConfig;
#endregion

/*  OCEANCYAN TECH HEADER
 VUSIC PLAYER - VERSION v1.0.8.0
© OCEANCYAN TECH 2026

PAGE - ALBUMVIEW
BUILD 241126
 */
namespace Vusic_Player.Pages.Views;

public sealed partial class AlbumView : Page, INotifyPropertyChanged
{
    #region Fields
    public event PropertyChangedEventHandler? PropertyChanged;

    #endregion
    private ObservableCollection<SongModel> _foundSongs = new();
    public ObservableCollection<SongModel> FoundSongs
    {
        get => _foundSongs;
        set
        {
            if (_foundSongs != value)
            {
                _foundSongs = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FoundSongs)));
            }
        }
    }
    private bool _isRenaming = false;

    private ObservableCollection<ArtistShow> ArtistShows { get; set; } = new ObservableCollection<ArtistShow>();
    public AlbumView()
    {
        InitializeComponent();

    }
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _debouncers = new();


    private CancellationTokenSource? _artistReloadCts;

    private async void FoundSongs_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Remove ||
          e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Add ||
          e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Move
          )
        {

        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
    }
    private AlbumContext? _activeAlbum;
    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        var myApp = (App)Application.Current;
        if (myApp.SelectedAlbum != null)
        {
            _activeAlbum = myApp.SelectedAlbum;
        }
        if (e.Parameter is string AlbumName)
        {

            if (myApp.SelectedAlbum == null)
            {
                myApp.SelectedAlbum = new AlbumContext { Name = AlbumName };

            }
            else
            {
                myApp.SelectedAlbum.Name = AlbumName;
            }
            _activeAlbum = myApp.SelectedAlbum;
        }
        if (_activeAlbum == null) return;
        LoadAlbumCoverSaved();
        txtAlbumName.Text = _activeAlbum.Name ?? string.Empty;
        try
        {
            await LoadAlbumFiles(txtAlbumName.Text);

        }
        catch (Exception ex)
        {
            Logger.Log("Failed to load album songs: " + ex.Message, "AlbumView.LoadSongs", Logger.LogLevelType.Error);
        }
        base.OnNavigatedTo(e);
    }
    CancellationTokenSource? ct;
    CancellationTokenSource? ctartists;
    private async Task LoadAlbumArtists()
    {
        ctartists?.Cancel();
        ctartists?.Dispose();
        ctartists = new CancellationTokenSource();
        var token = ctartists.Token;
        ArtistShows.Clear();
        try
        {
            var currentSettings = await SettingsLoader.LoadSettingsAsync();
            var groupedArtists = FoundSongs.Where(song => song.Artist != null && !string.IsNullOrEmpty(song.Artist)).GroupBy(song => song.Artist).ToList();
            List<string> artistsList = new List<string>();
            foreach (var group in groupedArtists)
            {
                token.ThrowIfCancellationRequested();
                var existingArtist = currentSettings.ArtistsList?
                    .FirstOrDefault(a => a.Name == group.Key);
                string thumbnail = IconHolder.Instance.DefaultArtist;

                if (existingArtist != null && existingArtist.Thumbnail is string str)
                {
                    thumbnail = str;
                }
                var artistShow = new ArtistShow { ArtistName = group.Key, Songs = group.ToList(), ArtistThumbnail = thumbnail, ArtistThumbnailImage = new BitmapImage(new Uri(thumbnail)) };
                ArtistShows.Add(artistShow);
                artistsList.Add(group.Key);
            }
            txtArtistsInvolved.Text = $"• {string.Join(", ", artistsList)}";
        }
        catch (OperationCanceledException)
        {

        }
    }

    private async Task LoadAlbumFiles(string AlbumName)
    {
        ct?.Cancel();
        ct?.Dispose();
        ct = new CancellationTokenSource();
        var token = ct.Token;
        foreach (var song in FoundSongs)
        {
            song.ClearListener();
        }
        FoundSongs.Clear();
        try
        {
            var songModels = await Task.Run(() =>
            {
                var results = new List<SongModel>();
                foreach (var song in FilesInDatabase.rawSongs)
                {
                    token.ThrowIfCancellationRequested();
                    if (song.AlbumName is not null && song.AlbumName.Contains(AlbumName, StringComparison.OrdinalIgnoreCase))
                    {
                        results.Add(new SongModel
                        {
                            Title = song.Title,
                            AlbumName = song.AlbumName,
                            Artist = song.Artist,
                            SongDuration = song.SongDuration,
                            FilePath = song.FilePath,
                            IsFileMissing = !File.Exists(song.FilePath)
                        });
                    }
                }
                return results;
            }, token);
            token.ThrowIfCancellationRequested();
            FoundSongs = new ObservableCollection<SongModel>(songModels);

        }
        catch (OperationCanceledException)
        {

        }
        finally
        {
            await LoadAlbumArtists();
        }
        foreach (var song in FoundSongs)
        {
            song.FileMetadataChanged += ((string metadata) =>
            {
                if (metadata == "AlbumName")
                {
                    DispatcherQueue.TryEnqueue(async () =>
                    {
                        if (song.AlbumName != AlbumName)
                        {
                            FoundSongs.Remove(song);
                            await LoadAlbumArtists();
                        }
                    });
                }

            });
        }
    }

    private readonly PlaylistDurationString _durationConverter = new();
    public string FormatTotalDuration(int count)
    {
        return (string)_durationConverter.Convert(FoundSongs, typeof(string), null!, string.Empty);
    }

    private async void LoadAlbumCoverSaved()
    {
        if (_activeAlbum != null)
        {
            Uri fallbackUri = new Uri(IconHolder.Instance.DefaultAlbum);
            var currentSettings = await SettingsLoader.LoadSettingsAsync();
            var existing = currentSettings.AlbumsList?
                .FirstOrDefault(a => a.Name == _activeAlbum.Name);
            if (existing != null && !string.IsNullOrEmpty(existing.Thumbnail))
            {
                try
                {
                    imgAlbumCover.Source = new BitmapImage(new Uri(existing.Thumbnail));
                }
                catch (Exception ex)
                {
                    Logger.Log($"Failed to load thumbnail, reverting to default: {ex.Message}", "AlbumView.LoadAlbumCover", Logger.LogLevelType.Error);
                    imgAlbumCover.Source = new BitmapImage(fallbackUri);
                }
            }
            else
            {

                imgAlbumCover.Source = new BitmapImage(fallbackUri);
            }
        }
    }
    private void imgAlbumCover_Tapped(object sender, TappedRoutedEventArgs e)
    {

    }

    private void txtRename_GotFocus(object sender, RoutedEventArgs e)
    {
        txtRename.SelectAll();
    }

    private void btnRename_Click(object sender, RoutedEventArgs e)
    {
        txtRename.Text = txtAlbumName.Text;
    }

    private async void btnRenameAlbum_Click(object sender, RoutedEventArgs e)
    {
        if (_isRenaming) return;
        _isRenaming = true;
        btnRenameAlbum.IsEnabled = false;
        var currentSettings = await SettingsLoader.LoadSettingsAsync();
        var albums = currentSettings.AlbumsList;
        var existalbum = albums.FirstOrDefault(p => p.Name == txtAlbumName.Text);
        if (existalbum == null) return;
        string newAlbumName = txtRename.Text?.Trim() ?? "";

        if (string.IsNullOrEmpty(newAlbumName))
        {
            _isRenaming = false;
            btnRenameAlbum.IsEnabled = true;
            return;
        }

        var filePathsToProcess = FoundSongs
        .Where(s => !string.IsNullOrEmpty(s.FilePath))
        .Select(s => s.FilePath)
        .ToList();
        try
        {
            List<string> filepathstemp = new List<string>();
            await Task.Run(() =>
            {
                foreach (var filePath in filePathsToProcess)
                {
                    AudioMetadata.ChangeAlbumName(filePath, newAlbumName);
                }
            });

            if (existalbum != null)
            {
                existalbum.Name = newAlbumName;
                await SettingsLoader.SaveSettingsAsync(currentSettings);
            }



            txtAlbumName.Text = newAlbumName;
            flyoutRename.Hide();
        }
        catch (Exception ex)
        {
            Logger.Log(ex.Message, "AlbumView.RenameAlbum", Logger.LogLevelType.Error);
        }
        finally
        {
            _isRenaming = false;
            btnRename.IsEnabled = true;
        }

    }
    private void OceanContentDialog_PrimaryRequested()
    {
        OceanContentDialog.HideDlg();
        MainWindow.ShowWindow();
    }

    private void btnPlayAll_Click(object sender, RoutedEventArgs e)
    {
        var liststring = new List<string>();
        foreach (var item in FoundSongs)
        {
            liststring.Add(item.FilePath);
        }
        QueueService.AddToQueueAndPlay(liststring, btnShuffle.IsChecked ?? false, false);
    }

    private void btnShuffle_Checked(object sender, RoutedEventArgs e)
    {
        QueueService.ToggleShuffle(btnShuffle.IsChecked ?? false);
    }

    private async void btnAddSongs_Click(object sender, RoutedEventArgs e)
    {
        if (App.MainWindowInstance == null) return;

        var files = await FilePickers.MediaPicker.PickMultipleAudioFilesAsync(App.MainWindowInstance, "Choose files");
        if (files == null || !files.Any()) return;

        string targetAlbum = txtAlbumName?.Text?.Trim() ?? "";

        foreach (var song in files)
        {
            var filepath = song.Path;
            var exist = FoundSongs.FirstOrDefault(p => p.FilePath == filepath);
            if (exist == null)
            {
                if (AudioMetadata.ChangeAlbumName(song.Path, targetAlbum) == false)
                {
                    Debug.WriteLine($"ERROR OCCURED IN ADDING {filepath} TO ALBUM: " + targetAlbum);
                }
            }

        }
    }

    private async void btnSetAlbumCover_Click(object sender, RoutedEventArgs e)
    {
        if (App.MainWindowInstance == null) return;
        var file = await FilePickers.MediaPicker.PickSingleImageFileAsync(App.MainWindowInstance, "Choose Album Cover");

        if (file != null)
        {
            imgAlbumCover.Source = new BitmapImage(new Uri(file.Path));
            var currentSettings = await SettingsLoader.LoadSettingsAsync();
            var albums = currentSettings.AlbumsList;
            var existingAlbum = albums.FirstOrDefault(a => a.Name == txtAlbumName.Text);

            if (existingAlbum != null)
            {
                existingAlbum.Thumbnail = file.Path;
            }
            else
            {
                var newAlbum = new AlbumModel
                {
                    Name = txtAlbumName.Text,
                    Thumbnail = file.Path
                };
                albums.Add(newAlbum);
            }
            mnftRemoveImage.Visibility = Visibility.Visible;
            await SettingsLoader.SaveSettingsAsync(currentSettings);
        }
    }
    private async void Refresh()
    {
        try
        {
            await LoadAlbumFiles(txtAlbumName.Text);
        }
        catch (Exception ex)
        {
            Logger.Log("Failed to refresh album contents: " + ex.Message, "AlbumView.Refresh", Logger.LogLevelType.Error);
        }

    }

    private async void btnRefresh_Click(object sender, RoutedEventArgs e)
    {
        Refresh();
    }

    private void btnFindAlbumCoverOnline_Click(object sender, RoutedEventArgs e)
    {
        if (App.MainWindowInstance == null) return;
        CheckInternet.SetImage -= CheckInternet_SetImage;
        CheckInternet.SetImage += CheckInternet_SetImage;
        OceanContentDialog.Show("Find Album Cover Online", "Set", "", "Cancel", OceanDialogWindow.ContentType.OnlineArtistPicture, OceanContentDialogDefault.Primary, XamlRoot, 800, 760, OceanContentDialogType.Elevated, App.MainWindowInstance, "", "", "", new ObservableCollection<SongModel>(), "", "", "", txtAlbumName.Text);

        OceanContentDialog.PrimaryRequested -= OceanContentDialog_PrimaryRequested;
    }
    private void CheckInternet_SetImage()
    {
        LoadImage(CheckInternet.UrlToDownload);
    }
    public async void LoadImage(string filePath)
    {
        try
        {
            var file = await Windows.Storage.StorageFile.GetFileFromPathAsync(filePath);
            using (var stream = await file.OpenAsync(Windows.Storage.FileAccessMode.Read))
            {
                var bitmap = new BitmapImage();
                await bitmap.SetSourceAsync(stream);
                imgAlbumCover.Source = bitmap;
            }
            var currentSettings = await SettingsLoader.LoadSettingsAsync();
            var albums = currentSettings.AlbumsList;
            var existingAlbum = albums.FirstOrDefault(a => a.Name == txtAlbumName.Text);

            if (existingAlbum != null)
            {
                existingAlbum.Thumbnail = file.Path;
            }
            else
            {
                var newAlbum = new AlbumModel
                {
                    Name = txtAlbumName.Text,
                    Thumbnail = file.Path
                };
                albums.Add(newAlbum);
            }
            await SettingsLoader.SaveSettingsAsync(currentSettings);
        }
        catch (Exception ex)
        {
            Logger.Log(ex.Message, "AlbumView.LoadOnlineImage", Logger.LogLevelType.Error);
        }
    }

    private void ppArtist_Tapped(object sender, TappedRoutedEventArgs e)
    {

    }

    private void HyperlinkButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is HyperlinkButton hyp && hyp.DataContext is ArtistShow artist && artist.ArtistName is string artistname)
        {
            if (App.NavigationFrame != null)
            {
                App.NavigationFrame.Navigate(typeof(ArtistView), artistname);
            }
        }
    }

    private async void mnftRemoveImage_Click(object sender, RoutedEventArgs e)
    {
        imgAlbumCover.Source = new BitmapImage(new Uri(IconHolder.Instance.DefaultAlbum));
        var currentSettings = await SettingsLoader.LoadSettingsAsync();
        var list = currentSettings.AlbumsList;
        var existing = list.FirstOrDefault(a => a.Name == txtAlbumName.Text);

        if (existing != null)
        {
            existing.Thumbnail = "";
        }
        else
        {
            var newAlbum = new AlbumModel
            {
                Name = txtAlbumName.Text,
                Thumbnail = ""
            };
            list.Add(newAlbum);
        }
        await SettingsLoader.SaveSettingsAsync(currentSettings);
    }

    private async void btnAddtoQueue_Click(object sender, RoutedEventArgs e)
    {
        var liststring = new List<string>();
        foreach (var item in FoundSongs)
        {
            liststring.Add(item.FilePath);
        }
        QueueService.AddToQueueAndPlay(liststring, false, false);
        ttAddedtoQueue.IsOpen = true;
        await Task.Delay(2000);
        ttAddedtoQueue.IsOpen = false;
    }
}
