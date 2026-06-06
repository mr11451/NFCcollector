using System.Collections.ObjectModel;
using System.Windows;
using NFCcollector.Services;

namespace NFCcollector
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly NfcReaderService _nfcReaderService;
        private readonly CsvStorageService _csvStorageService;
        private ObservableCollection<NfcRecord> _nfcRecords;

        public MainWindow()
        {
            InitializeComponent();

            _nfcReaderService = new NfcReaderService();
            _csvStorageService = new CsvStorageService();
            _nfcRecords = new ObservableCollection<NfcRecord>();

            UidListBox.ItemsSource = _nfcRecords;

            InitializeServices();
            LoadData();
        }

        private void InitializeServices()
        {
            _nfcReaderService.CardRead += OnCardRead;
            _nfcReaderService.ReaderError += OnReaderError;
            _nfcReaderService.StatusChanged += OnStatusChanged;
        }

        private void LoadData()
        {
            try
            {
                var records = _csvStorageService.LoadRecords();
                foreach (var record in records)
                {
                    _nfcRecords.Add(record);
                }
                StatusText.Text = records.Count > 0 
                    ? $"読み込み完了: {records.Count}件のレコード" 
                    : "準備完了";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"読み込みエラー: {ex.Message}";
                MessageBox.Show(ex.Message, "エラー", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void StartButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _nfcReaderService.Start();
                StartButton.IsEnabled = false;
                StopButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                StatusText.Text = $"エラー: {ex.Message}";
                MessageBox.Show(ex.Message, "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            _nfcReaderService.Stop();
            StartButton.IsEnabled = true;
            StopButton.IsEnabled = false;
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            _nfcRecords.Clear();
            StatusText.Text = _nfcReaderService.IsMonitoring 
                ? "読み取り中 - リストをクリアしました" 
                : "準備完了 - リストをクリアしました";
        }

        private void OnCardRead(object? sender, CardReadEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                // 既存のUIDを検索
                var existingRecord = _nfcRecords.FirstOrDefault(r => r.Uid == e.Uid);

                if (existingRecord != null)
                {
                    // 重複している場合、ユーザーに選択させる
                    var result = MessageBox.Show(
                        $"UID: {e.Uid}\n\nこのUIDは既に登録されています。\n\n現在のデータ: {existingRecord.Data}\n新しいデータ: {e.Data}\n\n上書きしますか？\n\n「はい」: 上書き\n「いいえ」: 新規追加\n「キャンセル」: 何もしない",
                        "重複UID検出",
                        MessageBoxButton.YesNoCancel,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        // 上書き
                        existingRecord.Data = e.Data;
                        StatusText.Text = $"上書きしました: {e.Uid}";
                    }
                    else if (result == MessageBoxResult.No)
                    {
                        // 新規追加
                        var record = new NfcRecord
                        {
                            Uid = e.Uid,
                            Data = e.Data,
                            Description = string.Empty
                        };
                        _nfcRecords.Add(record);
                        StatusText.Text = $"新規追加しました: {e.Uid} (合計: {_nfcRecords.Count})";
                    }
                    else
                    {
                        StatusText.Text = $"キャンセルされました: {e.Uid}";
                    }
                }
                else
                {
                    // 新しいUID
                    if (SkipDescriptionCheckBox.IsChecked == true)
                    {
                        // 説明入力を省略
                        var record = new NfcRecord
                        {
                            Uid = e.Uid,
                            Data = e.Data,
                            Description = string.Empty
                        };
                        _nfcRecords.Add(record);
                        StatusText.Text = $"読み取り成功: {e.Uid} (合計: {_nfcRecords.Count})";
                    }
                    else
                    {
                        // 説明入力ダイアログを表示
                        var promptMessage = $"UID: {e.Uid}";
                        if (!string.IsNullOrEmpty(e.Data))
                        {
                            promptMessage += $"\nデータ: {e.Data}";
                        }
                        promptMessage += "\n\n説明を入力してください:";

                        var inputDialog = new InputDialog(promptMessage);
                        if (inputDialog.ShowDialog() == true)
                        {
                            var record = new NfcRecord
                            {
                                Uid = e.Uid,
                                Data = e.Data,
                                Description = inputDialog.InputText
                            };
                            _nfcRecords.Add(record);
                            StatusText.Text = $"読み取り成功: {e.Uid} (合計: {_nfcRecords.Count})";
                        }
                        else
                        {
                            StatusText.Text = $"キャンセルされました: {e.Uid}";
                        }
                    }
                }
            });
        }

        private void OnReaderError(object? sender, ReaderErrorEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                StatusText.Text = e.ErrorMessage;
                if (!_nfcReaderService.IsMonitoring)
                {
                    StartButton.IsEnabled = true;
                    StopButton.IsEnabled = false;
                }
            });
        }

        private void OnStatusChanged(object? sender, string e)
        {
            Dispatcher.Invoke(() =>
            {
                StatusText.Text = e;
            });
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            _nfcReaderService.Stop();

            try
            {
                _csvStorageService.SaveRecords(_nfcRecords);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            _nfcReaderService.Dispose();
            base.OnClosing(e);
        }
    }
}