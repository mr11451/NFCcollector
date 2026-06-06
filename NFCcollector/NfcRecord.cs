namespace NFCcollector
{
    public class NfcRecord
    {
        public string Uid { get; set; } = string.Empty;
        public string Data { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        public override string ToString()
        {
            if (!string.IsNullOrWhiteSpace(Description))
            {
                return $"{Uid} - {Description}";
            }
            else if (!string.IsNullOrWhiteSpace(Data))
            {
                return $"{Uid} - {Data}";
            }
            else
            {
                return Uid;
            }
        }
    }
}
