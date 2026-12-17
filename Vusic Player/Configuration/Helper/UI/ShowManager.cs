// Copyright © OceanCyan Tech 2026 - Vusic Player Version 1.0.8.0 (Build 241126) . All Rights Reserved.
// Licensed under the GNU License. See LICENSE in the project root.

using Microsoft.UI.Dispatching;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Threading;
using Vusic_Player.Configuration.ClassModels;
using Vusic_Player.Configuration.Helper.FileSystem;
using Vusic_Player.Configuration.UserSettings;

namespace Vusic_Player.Configuration.Helper.UI
{
    public class ShowManager : INotifyPropertyChanged
    {
        public static ShowData mainShowPlayable = new ShowData();
        #region INotifyImplementation
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        }
        #endregion

        public static bool isLastEpisode = false;
        public static int currentseason = 1;
        public static int currentepisode = 1;
        public static int totalepisodecount = 1;
        public static bool isNextSeasonAvailable = false;
        public static string ShowDirectory = "";
        public static string CurrentEpisodePath = "";
        public static ShowManager showManagerInstance = new ShowManager();
        private Show _currentshow = new Show();
        public Show CurrentShow
        {
            get => _currentshow;
            set
            {
                if (_currentshow != value)
                {
                    _currentshow = value;
                    OnPropertyChanged();
                }
            }
        }


        public static void GetNextSeasonEpisodes()
        {

        }
        public static void UpdateCurrentSeason(string FilePath)
        {
            if (FilePath != null)
            {
                string pattern = @"\b(season\s*|s)(\d+)\b";
                string rootdirectory = Path.GetDirectoryName(FilePath) ?? string.Empty;
                if (rootdirectory != null)
                {
                    Match match = Regex.Match(rootdirectory, pattern, RegexOptions.IgnoreCase);
                    if (match.Success)
                    {
                        int seasonNum = Convert.ToInt32(match.Groups[2].Value);
                        currentseason = seasonNum;
                    }
                }
            }
        }
        public static async Task<List<string>> GetEpisodes(string SeasonDirectory)
        {
            var episodes = new List<string>();
            var episodePatterns = new List<string> {
                @"(?i)(?:s\d+)?e(\d+)\b", @"(?i)e(\d+)(?:[-_]?e?(\d+))?\b",
                @"(?i)\b(?:ep|episode)(?:\s*|\s*\.\s*)(\d+)\b", @"(?i)\b\d+x(\d+)\b",
                @"\[(\d+)\]", @"\((\d+)\)", @"(?<=\s+|-|_|#)(\d+)(?=\.\w+$|\s+|-|_)"
            };
            var videoFiles = Directory.EnumerateFiles(SeasonDirectory)
                                            .Where(file => File.Exists(file) && ExtensionVerifier.FileTypeExtension(file) == ExtensionVerifier.FileTypeEnum.Video)
                                            .OrderBy(file => file)
                                            .ToList();
            foreach (var video in videoFiles)
            {
                foreach (var episodePattern in episodePatterns)
                {
                    Match match = Regex.Match(Path.GetFileName(video), episodePattern, RegexOptions.IgnoreCase);
                    if (match.Success)
                    {
                        episodes.Add(video);
                    }
                }
            }
            return episodes.OrderBy(p => p).ToList();
        }
        public static async Task<List<EpisodeModel>> GetEpisodeModels(string SeasonDirectory)
        {
            var episodes = new List<EpisodeModel>();
            var episodePatterns = new List<string> {
                @"(?i)(?:s\d+)?e(\d+)\b", @"(?i)e(\d+)(?:[-_]?e?(\d+))?\b",
                @"(?i)\b(?:ep|episode)(?:\s*|\s*\.\s*)(\d+)\b", @"(?i)\b\d+x(\d+)\b",
                @"\[(\d+)\]", @"\((\d+)\)", @"(?<=\s+|-|_|#)(\d+)(?=\.\w+$|\s+|-|_)"
            };
            var videoFiles = Directory.EnumerateFiles(SeasonDirectory)
                                            .Where(file => File.Exists(file) && ExtensionVerifier.FileTypeExtension(file) == ExtensionVerifier.FileTypeEnum.Video)
                                            .OrderBy(file => file)
                                            .ToList();
            foreach (var video in videoFiles)
            {
                foreach (var episodePattern in episodePatterns)
                {
                    Match match = Regex.Match(Path.GetFileName(video), episodePattern, RegexOptions.IgnoreCase);
                    if (match.Success)
                    {
                        if (App.MainWindowInstance != null)
                        {

                            App.MainWindowInstance.DispatcherQueue.TryEnqueue(async () =>
                            {
                                episodes.Add(new EpisodeModel { FilePath = video, Duration = await MetadataFetcher.GetDurationString(video), DurationTimeSpan = await MetadataFetcher.GetDuration(video), EpisodeName = $"Episode {match.Groups[2].Value}" });

                            });
                        }
                    }
                }
            }
            return episodes.OrderBy(p => p.EpisodeName).ToList();
        }

        public static async Task<List<SeasonItem>> GetSeasons(string ShowDirectory)
        {
            if (!Directory.Exists(ShowDirectory)) return new List<SeasonItem>();
            var seasons = new ObservableCollection<SeasonItem>();
            string seasonpattern = @"\b(season\s*|s[\s._-]*?)(\d+)\b";
            var primaryFolders = Directory.GetDirectories(ShowDirectory, "*", SearchOption.TopDirectoryOnly).ToList();
            primaryFolders.Insert(0, ShowDirectory);
            foreach (var path in primaryFolders)
            {

                Match match = Regex.Match(new DirectoryInfo(path).Name, seasonpattern, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    int seasonNumber = Convert.ToInt32(match.Groups[2].Value);
                    var episodes = await GetEpisodes(path);
                    seasons.Add(new SeasonItem { Episodes = new List<string>(episodes), Path = path, SeasonID = Guid.NewGuid().ToString(), SeasonNumber = seasonNumber });
                }
            }

            return seasons.OrderBy(p => p.SeasonName).ToList();
        }
        public static ObservableCollection<EpisodeModel> EpisodeList = new();
        public static async void LoadAvailableShow(string EpisodePath)
        {
            EpisodeList.Clear();
            Debug.WriteLine("Yes there are shows");
            var currentSettings = await SettingsLoader.LoadSettingsAsync();
            var shows = currentSettings.Shows;
            foreach (var show in shows)
            {
                Debug.WriteLine(show.Name + " Show Name");
                var directorypath = show.Directory;
                if (directorypath != null)
                {
                    Debug.WriteLine("not null " + directorypath);
                    bool isInsideAndExists = IsFileInDirectory(directorypath, EpisodePath)
                                && File.Exists(EpisodePath);
                    if (isInsideAndExists)
                    {
                        Debug.WriteLine("not null and exists");
                      //  CurrentShow = show;
                       // Debug.WriteLine("Season count: " + CurrentShow.SeasonCount);
                        string rootPath = directorypath;
                        if (Directory.Exists(rootPath))
                        {
                            var primaryFolders = Directory.GetDirectories(rootPath, "*", SearchOption.TopDirectoryOnly).ToList();
                            primaryFolders.Insert(0, rootPath);

                            string pattern = @"\b(season\s*|s[\s._-]*?)(\d+)\b";

                            foreach (string path in primaryFolders)
                            {
                                string folderName = Path.GetFileName(path);
                                Match match = Regex.Match(folderName, pattern, RegexOptions.IgnoreCase);

                                if (path == rootPath) match = Regex.Match(new DirectoryInfo(rootPath).Name, pattern, RegexOptions.IgnoreCase);

                                if (match.Success)
                                {
                                    int seasonNum = Convert.ToInt32(match.Groups[2].Value);
                                    string seasonName = $"Season {seasonNum}";

                                }
                            }
                        }

                    }
                    return;
                }
            }
        }

        public static bool IsFileInDirectory(string directoryPath, string filePath)
        {
            string fullDirPath = Path.GetFullPath(directoryPath);
            string fullFilePath = Path.GetFullPath(filePath);

            if (!fullDirPath.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                fullDirPath += Path.DirectorySeparatorChar;
            }

            return fullFilePath.StartsWith(fullDirPath, StringComparison.OrdinalIgnoreCase);
        }
        public static async void PlayNextEpisode()
        {
            for (currentepisode = 0; currentepisode < totalepisodecount; currentepisode++)
            {
                if (currentepisode == totalepisodecount - 2)
                {
                    var currentSettings = await SettingsLoader.LoadSettingsAsync();
                    var showsavail = currentSettings.Shows;
                    //     var existshow = 
                    // foreach(var show in showsavail)
                }
            }
        }
    }
}
