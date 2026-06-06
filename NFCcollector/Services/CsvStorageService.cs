using System.Collections.ObjectModel;
using System.IO;
using System.Text;

namespace NFCcollector.Services
{
    public class CsvStorageService
    {
        private const string DefaultCsvFilePath = "NFC_list.csv";
        private readonly string _csvFilePath;

        public CsvStorageService() : this(DefaultCsvFilePath)
        {
        }

        public CsvStorageService(string csvFilePath)
        {
            _csvFilePath = csvFilePath;
        }

        public List<NfcRecord> LoadRecords()
        {
            var records = new List<NfcRecord>();

            try
            {
                if (File.Exists(_csvFilePath))
                {
                    var lines = File.ReadAllLines(_csvFilePath, Encoding.UTF8);

                    foreach (var line in lines)
                    {
                        if (!string.IsNullOrWhiteSpace(line) && line != "UID,Data,Description")
                        {
                            var parts = line.Split(',', 3);
                            if (parts.Length >= 1)
                            {
                                var record = new NfcRecord
                                {
                                    Uid = parts[0],
                                    Data = parts.Length >= 2 ? parts[1] : string.Empty,
                                    Description = parts.Length >= 3 ? parts[2] : string.Empty
                                };
                                records.Add(record);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new IOException($"CSVファイルの読み込みに失敗しました: {ex.Message}", ex);
            }

            return records;
        }

        public void SaveRecords(IEnumerable<NfcRecord> records)
        {
            try
            {
                using var writer = new StreamWriter(_csvFilePath, false, Encoding.UTF8);
                writer.WriteLine("UID,Data,Description");

                foreach (var record in records)
                {
                    writer.WriteLine($"{record.Uid},{record.Data},{record.Description}");
                }
            }
            catch (Exception ex)
            {
                throw new IOException($"CSVファイルの保存に失敗しました: {ex.Message}", ex);
            }
        }
    }
}
