using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace Vusic_Player.Configuration.ClassModels
{
    public class EpisodeModel : INotifyPropertyChanged
    {
        private string _episodeName = "";
        public string EpisodeName
        {
            get => _episodeName;
            set { _episodeName = value; OnPropertyChanged(); }
        }
        private string _episodeCount = "";
        public string EpisodeCount
        {
            get => _episodeCount;
            set { _episodeCount = value; OnPropertyChanged(); }
        }
        private string _description = "No description available!";
        private string _duration = "00:00:00";
        public string Description
        {
            get => _description;
            set { _description = value; OnPropertyChanged(); }
        }
        private TimeSpan? _durationtimespan;
        public TimeSpan? DurationTimeSpan
        {
            get => _durationtimespan;
            set { if (_durationtimespan != value) { _durationtimespan = value; OnPropertyChanged(); } }
        }

        public string Duration
        {
            get => _duration;
            set { _duration = value; OnPropertyChanged(); }
        }
        public string FilePath { get; set; } = "";
        public string? CurrentShowDirectory { get; set; }
        [JsonIgnore]
        private BitmapImage? _thumbnail;
        public BitmapImage? Thumbnail
        {
            get => _thumbnail;
            set
            {
                _thumbnail = value;
                OnPropertyChanged(); // Crucial for telling WinUI to draw the image
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

}
