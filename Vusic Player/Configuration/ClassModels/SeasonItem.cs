// Copyright © OceanCyan Tech 2026 - Vusic Player Version 1.0.8.0 (Build 241126) . All Rights Reserved.
// Licensed under the GNU License. See LICENSE in the project root.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Vusic_Player.Configuration.ClassModels
{
    public class SeasonItem : INotifyPropertyChanged
    {
        #region Back Properties
        private int _seasonnumber = 1;
        private string _path = "";
        private List<string> _episodes = new List<string>();
        private string _seasonid = "";
        #endregion
        #region Main Properties
        public string SeasonName => $"Season {SeasonNumber.ToString("00")}";
        public int SeasonNumber
        {
            get => _seasonnumber;
            set
            {
                if (_seasonnumber != value)
                {
                    _seasonnumber = value;
                    OnPropertyChanged();
                }
            }
        }
        public string Path
        {
            get => _path;
            set
            {
                if (_path != value)
                {
                    _path = value;
                    OnPropertyChanged();
                }
            }
        }
        public List<string> Episodes
        {
            get => _episodes;
            set
            {
                if (_episodes != value)
                {
                    _episodes = value;
                    OnPropertyChanged();
                }
            }
        }
        public string SeasonID
        {
            get => _seasonid;
            set
            {
                if (_seasonid != value)
                {
                    _seasonid = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion
        #region INotifyImplementation
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        }
        #endregion
    }
}
