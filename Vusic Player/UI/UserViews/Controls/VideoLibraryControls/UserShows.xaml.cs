// Copyright © OceanCyan Tech 2026 - Vusic Player Version 1.0.8.0 (Build 241126) . All Rights Reserved.
// Licensed under the GNU License. See LICENSE in the project root.

#region Namespaces
using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Vusic_Player.Configuration.ClassModels;
using Vusic_Player.Configuration.Helper.FileSystem;
using Vusic_Player.Configuration.Helper.UI;
using Vusic_Player.Configuration.Helper.UI.Creation;
using Vusic_Player.Configuration.Playback;
using Vusic_Player.Configuration.UserSettings;
using Vusic_Player.Pages;
using Vusic_Player.Pages.Views;
using Vusic_Player.UI.Dialogs.OceanDialogConfig; 
#endregion




namespace Vusic_Player.UI.UserViews.Controls.VideoLibraryControls
{
    #region Converters
    public class CountToVisibility : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is int count)
            {
                return count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }

            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
    public class CountToVisibilityReverse : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is int count)
            {
                return count == 0 ? Visibility.Collapsed : Visibility.Visible;
            }

            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    } 
    #endregion

    public sealed partial class UserShows : UserControl
    {
        #region Fields
        ShowCreationValues Instance => ShowCreationValues.Instance;
        string posterpath = "";

        #endregion

        #region Checkbox Events
        private void chkSelect_Checked(object sender, RoutedEventArgs e)
        {
            bool isChecked = chkSelect.IsChecked ?? false;

            grdViewShows.SelectionMode = isChecked ? ListViewSelectionMode.Multiple : ListViewSelectionMode.Single;
            selectMoreOptions.Visibility = isChecked ? Visibility.Visible : Visibility.Collapsed;
            ttEditShow.IsOpen = false;

        }

        private void chckSelectAll_Checked(object sender, RoutedEventArgs e)
        {
            if (chckSelectAll.IsChecked == true)
                grdViewShows.SelectAll();
            else
                grdViewShows.DeselectAll();
        }

        #endregion

        #region MenuFlyout Click Events
        private void mnftOpenShow_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuFlyoutItem mnft && mnft.DataContext is Show show)
            {
                if (App.NavigationFrame != null)
                {
                    App.NavigationFrame.Navigate(typeof(ShowModel), show);
                }
            }
        }

        private async void mnftPlayShow_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is MenuFlyoutItem mnft && mnft.DataContext is Show show)) return;

            string rootPath = show.Directory;
            if (!Directory.Exists(rootPath)) return;

            string showNameText = txtShowName.Text;
            ttLoadingShow.IsOpen = true;

            try
            {
                var filepathsraw = await Task.Run(async () =>
                {

                    var seasons = await ShowManager.GetSeasons(rootPath);
                    var firstseason = seasons[0];
                    var episodes = firstseason.Episodes;
                    return (Seasons: seasons, Episodes: episodes);
                });

                if (filepathsraw.Episodes == null || filepathsraw.Episodes.Count == 0) return;
                List<EpisodeModel> episodeModels = new List<EpisodeModel>();
                for (int i = 0; i < filepathsraw.Episodes.Count; i++)
                {
                    var duration = await MetadataFetcher.GetDurationString(filepathsraw.Episodes[i]);
                    episodeModels.Add(new EpisodeModel { FilePath = filepathsraw.Episodes[i], Duration = duration, EpisodeName = $"Episode {i + 1}" });
                }
                QueueService.AddToQueue(filepathsraw.Episodes);

                if (filepathsraw.Seasons.Count > 0 && App.NavigationFrame != null)
                {
                    App.NavigationFrame.Navigate(typeof(VideoPlayer), new ShowData
                    {
                        ShowName = showNameText,
                        episodes = new List<EpisodeModel>(episodeModels),
                        ShowID = show.ShowID,
                        ShowSeasons = filepathsraw.Seasons,
                        CurrentSeasonNumber = filepathsraw.Seasons[0].SeasonNumber,
                        CurrentSeasonDirectory = filepathsraw.Seasons[0].Path
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error playing show: {ex.Message}");
            }
            finally
            {
                ttLoadingShow.IsOpen = false;
            }
        }
        private async void mnftEditShow_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuFlyoutItem mnft && mnft.DataContext is Show show)
            {
                ttEditShow.IsOpen = true;
                imgShowPoster.Source = new BitmapImage(new Uri(show.Poster));
                txtShowName.Text = show.Name;
                txtDescription.Text = show.Description;
                txtTags.Text = show.Tags;
                dtRelease.Date = show.ReleaseDate;
                txtFolderPath.Text = show.Directory;
                txtGenre.Text = show.Genre;
                txtCreators.Text = show.Creators;
                txtCast.Text = show.Crew;
                posterpath = show.Poster;
                btnSaveShowEdited.Click += (async (object sender, RoutedEventArgs e) =>
                {
                    if (txtShowName.Text == "")
                    {
                        txtShowName.Text = show.Name;
                    }
                    show.Name = txtShowName.Text;
                    show.Description = txtDescription.Text;
                    show.Tags = txtTags.Text;
                    show.ReleaseDate = dtRelease.Date;
                    show.Crew = txtCast.Text;
                    show.Creators = txtCreators.Text;
                    show.Genre = txtGenre.Text;
                    show.Directory = txtFolderPath.Text;
                    show.Poster = posterpath;

                    var currentSettings = await SettingsLoader.LoadSettingsAsync();
                    var existingshow = currentSettings.Shows.FirstOrDefault(p => p.ShowID == show.ShowID);
                    if (existingshow != null)
                    {
                        existingshow.Name = txtShowName.Text;
                        existingshow.Description = txtDescription.Text;
                        existingshow.Tags = txtTags.Text;
                        existingshow.ReleaseDate = dtRelease.Date;
                        existingshow.Crew = txtCast.Text;
                        existingshow.Creators = txtCreators.Text;
                        existingshow.Genre = txtGenre.Text;
                        existingshow.Directory = txtFolderPath.Text;
                        existingshow.Poster = posterpath;
                        var seasons = await ShowManager.GetSeasons(txtFolderPath.Text);
                        existingshow.SeasonCount = seasons.Count;
                        await SettingsLoader.SaveSettingsAsync(currentSettings);
                        ttEditShow.IsOpen = false;
                    }
                });
            }
        }

        private async void mnftDeleteShow_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuFlyoutItem mnft && mnft.DataContext is Show show)
            {
                if (App.MainWindowInstance == null) return;
                OceanContentDialog.Show("Confirm Delete", "Delete", "", "Cancel", OceanDialogWindow.ContentType.MessageShow, OceanContentDialogDefault.Primary, XamlRoot, 400, 400, OceanContentDialogType.Elevated, App.MainWindowInstance, "deleteicon", "", "", new ObservableCollection<SongModel>(), "", $"Are you sure you want to delete the show '{show.Name}'? This cannot be undone.", "warning");
                OceanContentDialog.PrimaryRequested += (async () =>
                {
                    OceanContentDialog.HideDlg();
                    MainWindow.ShowWindow();
                    Instance.ShowsMaster.Remove(show);
                    ttEditShow.IsOpen = false;
                    var currentSettings = await SettingsLoader.LoadSettingsAsync();
                    var settingToRemove = currentSettings.Shows.FirstOrDefault(p => p.ShowID == show.ShowID);
                    if (settingToRemove != null)
                    {
                        currentSettings.Shows.Remove(settingToRemove);
                        await SettingsLoader.SaveSettingsAsync(currentSettings);
                    }

                });
            }
        }
        #endregion

        #region Button Click Events
        private void btnRemoveShows_Click(object sender, RoutedEventArgs e)
        {
            var selected = grdViewShows.SelectedItems.Cast<Show>().ToList();
            if (App.MainWindowInstance == null) return;
            OceanContentDialog.Show("Confirm Delete", "Delete", "", "Cancel", OceanDialogWindow.ContentType.MessageShow, OceanContentDialogDefault.Primary, XamlRoot, 400, 400, OceanContentDialogType.Elevated, App.MainWindowInstance, "deleteicon", "", "", new ObservableCollection<SongModel>(), "", $"Are you sure you want to delete the selected shows? This cannot be undone.", "warning");
            OceanContentDialog.PrimaryRequested += (async () =>
            {
                var currentSettings = await SettingsLoader.LoadSettingsAsync();
                OceanContentDialog.HideDlg();
                MainWindow.ShowWindow();

                foreach (var item in selected)
                {
                    var existingshow = currentSettings.Shows.FirstOrDefault(p => p.ShowID == item.ShowID);
                    if (existingshow != null)
                    {
                        currentSettings.Shows.Remove(existingshow);
                    }
                    Instance.ShowsMaster.Remove(item);
                }
                await SettingsLoader.SaveSettingsAsync(currentSettings);
                ttEditShow.IsOpen = false;
            });
        }
        private void btnNewShow_Click(object sender, RoutedEventArgs e)
        {
            if (App.MainWindowInstance == null) return;
            OceanContentDialog.Show("Create New Show Model", "Create", "", "Cancel", OceanDialogWindow.ContentType.ShowModel, OceanContentDialogDefault.Primary, XamlRoot, 600, 760, OceanContentDialogType.Elevated, App.MainWindowInstance, "addicon", "", "", new System.Collections.ObjectModel.ObservableCollection<SongModel>(), "", "", "", "", "", new PlaylistItem(), false, false);
            OceanContentDialog.PrimaryRequested += (async () =>
            {
                var seasons = await ShowManager.GetSeasons(Instance.Directory);
                var newshow = new Show { Name = Instance.ShowName, Description = Instance.Description, Genre = Instance.Genre, Creators = Instance.Creators, Crew = Instance.Cast, Directory = Instance.Directory, ShowID = Instance.ShowID, Tags = Instance.Tags, Poster = Instance.PosterPath, SeasonCount = seasons.Count };
                Instance.ShowsMaster.Add(newshow);
                var currentSettings = await SettingsLoader.LoadSettingsAsync();
                currentSettings.Shows.Add(newshow);
                await SettingsLoader.SaveSettingsAsync(currentSettings);
                OceanContentDialog.HideDlg();
                MainWindow.ShowWindow();
            });
        }

        private async void btnUploadShowPoster_Click(object sender, RoutedEventArgs e)
        {
            if (App.OceanDialogInstance == null) return;
            var image = await FilePickers.MediaPicker.PickSingleImageFileAsync(App.OceanDialogInstance, "Choose Poster");
            if (image != null)
            {
                imgShowPoster.Source = new BitmapImage(new Uri(image.Path));
                posterpath = image.Path;
            }

        }

        private async void btnBrowseDirectory_Click(object sender, RoutedEventArgs e)
        {
            if (App.OceanDialogInstance == null) return;
            var folder = await FilePickers.FolderPickerFunct.PickFolder(App.OceanDialogInstance, "Choose location", Windows.Storage.Pickers.PickerLocationId.VideosLibrary);
            if (folder != null)
            {
                txtFolderPath.Text = folder.Path;
                ToolTipService.SetToolTip(txtFolderPath, folder.Name);
            }
        }

        private void btnCancelEdit_Click(object sender, RoutedEventArgs e)
        {
            ttEditShow.IsOpen = false;
        }

        #endregion

        #region Miscellaneous
        public UserShows()
        {
            InitializeComponent();
        }

        private void grdViewShows_ItemClick(object sender, ItemClickEventArgs e)
        {
            var itemclicked = e.ClickedItem as Show;
            if (itemclicked == null) return;
            if (chkSelect.IsChecked == false)
            {
                if (App.NavigationFrame != null)
                {
                    App.NavigationFrame.Navigate(typeof(ShowModel), itemclicked);
                }
            }
        }
        #endregion
    }
}
