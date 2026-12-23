using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace BUJDB.Models
{
    public class CheckView : INotifyPropertyChanged
    {
        public long CheckOrderId { get; set; }
        public string OrderName { get; set; } = string.Empty;
        public string OrderDateOpenStr { get; set; } = string.Empty;
        public string Device { get; set; } = "—";
        public string Model { get; set; } = "—";
        public string Maker { get; set; } = "—";
        public string SerialNum { get; set; } = "—";
        public string CheckName { get; set; } = string.Empty;
        private string _statusName = string.Empty;
        public string StatusName
        {
            get => _statusName;
            set { _statusName = value; OnPropertyChanged(); }
        }
        private long _statusId;
        public long StatusId
        {
            get => _statusId;
            set { _statusId = value; OnPropertyChanged(); }
        }
        public string UserName { get; set; } = string.Empty;
        public DateTime DatePlanEnd { get; set; }
        public string DatePlanEndStr { get; set; } = string.Empty;

        // Для открытия папки
        public string OrderFolderName => $"{OrderDateOpenStr}_{OrderName}";

        // INotifyPropertyChanged
        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}