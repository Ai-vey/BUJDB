// BUJDB.Models.Order
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace BUJDB.Models
{
    public class Order : INotifyPropertyChanged
    {
        private long _id;
        private string _name = string.Empty;
        private long _clientId;
        private long _statusId;
        private DateTime _dateOpen;
        private DateTime _datePlanEnd;
        private DateTime? _dateFactEnd;
        private List<Set> _sets = new();
        private string _clientCompany = string.Empty;
        private string _statusName = string.Empty;

        public long Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }
        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }
        public long ClientId
        {
            get => _clientId;
            set { _clientId = value; OnPropertyChanged(); }
        }
        public long StatusId
        {
            get => _statusId;
            set
            {
                if (_statusId != value)
                {
                    _statusId = value;
                    OnPropertyChanged();
                }
            }
        }
        public DateTime DateOpen
        {
            get => _dateOpen;
            set { _dateOpen = value; OnPropertyChanged(); }
        }
        public DateTime DatePlanEnd
        {
            get => _datePlanEnd;
            set { _datePlanEnd = value; OnPropertyChanged(); }
        }
        public DateTime? DateFactEnd
        {
            get => _dateFactEnd;
            set { _dateFactEnd = value; OnPropertyChanged(); }
        }
        public List<Set> Sets
        {
            get => _sets;
            set { _sets = value; OnPropertyChanged(); }
        }
        public string ClientCompany
        {
            get => _clientCompany;
            set { _clientCompany = value; OnPropertyChanged(); }
        }
        public string StatusName
        {
            get => _statusName;
            set { _statusName = value; OnPropertyChanged(); }
        }

        public string DateOpenStr => DateOpen.ToString("dd.MM.yyyy");
        public string DatePlanEndStr => DatePlanEnd.ToString("dd.MM.yyyy");

        // Вспомогательные методы для работы с bytea
        public static byte[] ToBytes(string value) =>
            value != null ? Encoding.UTF8.GetBytes(value) : Array.Empty<byte>();
        public static string FromBytes(byte[] data) =>
            data != null && data.Length > 0 ? Encoding.UTF8.GetString(data) : string.Empty;
        public static byte[] DateToBytes(DateTime date) => ToBytes(date.ToString("dd.MM.yyyy"));
        public static byte[] DateToBytes(DateTime? date) => date.HasValue ? DateToBytes(date.Value) : Array.Empty<byte>();
        public static DateTime? DateFromBytes(byte[] data)
        {
            if (data == null || data.Length == 0) return null;
            var str = FromBytes(data);
            return DateTime.TryParseExact(str, "dd.MM.yyyy", null, System.Globalization.DateTimeStyles.None, out var dt) ? dt : (DateTime?)null;
        }

        public string ClientSurname { get; set; } = "";
        public string ClientName { get; set; } = "";
        public string ClientPatronymic { get; set; } = "";
        public string ClientPhone { get; set; } = "";
        public List<Contact> ClientContacts { get; set; } = new();

        // Метод для обновления StatusName по StatusId
        public void UpdateStatusName(List<StatusOrder> statuses)
        {
            var status = statuses.FirstOrDefault(s => s.Id == StatusId);
            StatusName = status?.Name ?? "—";
        }

        // INotifyPropertyChanged
        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}