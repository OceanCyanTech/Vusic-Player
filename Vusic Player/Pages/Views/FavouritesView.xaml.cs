// Copyright © OceanCyan Tech 2026 - Vusic Player Version 1.0.8.0 (Build 241126) . All Rights Reserved.
// Licensed under the GNU License. See LICENSE in the project root.

#region Namespaces
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Vusic_Player.Configuration.ClassModels;
using Vusic_Player.Configuration.Helper.FileSystem;
using Vusic_Player.Configuration.Playback;
using Vusic_Player.Configuration.UserSettings;
using File = System.IO.File;
#endregion


/*  OCEANCYAN TECH HEADER
VUSIC PLAYER - VERSION v1.0.8.0
© OCEANCYAN TECH 2026

PAGE - FAVOURITESVIEW
BUILD 241126
*/

namespace Vusic_Player.Pages.Views
{
    #region Converters
    public class FavToItems : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is int count)
            {
                return count == 1 ? $"• {count} favourite" : $"• {count} favourites";
            }

            return "0 items";
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotImplementedException();
        }
    }
    #endregion
    public sealed partial class FavouritesView : Page
    {
        #region Fields
        ObservableCollection<SongModel> FavouritesItemsCol = new ObservableCollection<SongModel>();
        #endregion

        #region Page Properties
        public FavouritesView()
        {
            InitializeComponent();
            lstViewFav.FavouritesRemoved -= LstViewFav_FavouritesRemoved;
            lstViewFav.FavouritesRemoved += LstViewFav_FavouritesRemoved;
        }
        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            FavouritesItemsCol.Clear();

            var currentSettings = await SettingsLoader.LoadSettingsAsync();
            var favourites = currentSettings?.Favourites;
            if (favourites == null) return;

            foreach (var favourite in favourites)
            {
                if (string.IsNullOrEmpty(favourite.FilePath) || !File.Exists(favourite.FilePath))
                    continue;

                FavouritesItemsCol.Add(await MetadataFetcher.GetSongModel(favourite.FilePath));
            }
        }
        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            lstViewFav.FavouritesRemoved -= LstViewFav_FavouritesRemoved;

            base.OnNavigatedFrom(e);
        }
        #endregion

        #region Helper
        private void LstViewFav_FavouritesRemoved(SongModel obj)
        {
            var exist = FavouritesItemsCol.ToList().FirstOrDefault(p => p.FilePath == obj.FilePath);
            if (exist != null)
            {
                FavouritesItemsCol.Remove(exist);
            }
        }
        #endregion

        #region Button Click Events
        private void btnPlayAll_Click(object sender, RoutedEventArgs e)
        {
            var liststring = new List<string>();
            foreach (var item in FavouritesItemsCol)
            {
                liststring.Add(item.FilePath);
            }
            QueueService.AddToQueueAndPlay(liststring, false, false);
        }

        private async void btnAddtoQueue_Click(object sender, RoutedEventArgs e)
        {
            var liststring = new List<string>();
            foreach (var item in FavouritesItemsCol)
            {
                liststring.Add(item.FilePath);
            }
            QueueService.AddToQueue(liststring);
            ttAddedtoQueue.IsOpen = true;
            await Task.Delay(2000);
            ttAddedtoQueue.IsOpen = false;
        }
        private async void btnAddItemsToFav_Click(object sender, RoutedEventArgs e)
        {
            if (App.MainWindowInstance == null) return;

            var media = await FilePickers.MediaPicker.PickMultipleMediaFilesAsync(
                App.MainWindowInstance,
                "Select Media to Add to Favourites"
            );

            if (media == null || media.Count == 0) return;

            var newMediaFiles = media
                .Where(item => !GlobalFavourites.Instance.IsFavourite(item.Path))
                .ToList();

            if (!newMediaFiles.Any()) return;

            await GlobalFavourites.Instance.SetFavouritesRangeAsync(
                newMediaFiles.Select(m => m.Path),
                add: true
            );

            foreach (var item in newMediaFiles)
            {
                FavouritesItemsCol.Add(await MetadataFetcher.GetSongModel(item.Path));
            }
        }
        #endregion
    }
}
