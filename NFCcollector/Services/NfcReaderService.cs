using PCSC;
using PCSC.Exceptions;
using PCSC.Monitoring;

namespace NFCcollector.Services
{
    public class NfcReaderService : IDisposable
    {
        private ISCardMonitor? _monitor;
        private string? _currentReaderName;

        public event EventHandler<CardReadEventArgs>? CardRead;
        public event EventHandler<ReaderErrorEventArgs>? ReaderError;
        public event EventHandler<string>? StatusChanged;

        public bool IsMonitoring { get; private set; }

        public void Start()
        {
            if (IsMonitoring)
            {
                throw new InvalidOperationException("監視は既に開始されています。");
            }

            try
            {
                using var context = ContextFactory.Instance.Establish(SCardScope.System);
                var readerNames = context.GetReaders();

                if (readerNames == null || readerNames.Length == 0)
                {
                    throw new InvalidOperationException("NFCリーダーが見つかりません。");
                }

                _currentReaderName = readerNames[0];

                var monitorFactory = MonitorFactory.Instance;
                _monitor = monitorFactory.Create(SCardScope.System);

                _monitor.CardInserted += OnCardInserted;
                _monitor.MonitorException += OnMonitorException;

                _monitor.Start(_currentReaderName);

                IsMonitoring = true;
                StatusChanged?.Invoke(this, $"読み取り中: {_currentReaderName}");
            }
            catch (Exception ex)
            {
                ReaderError?.Invoke(this, new ReaderErrorEventArgs(ex.Message));
                throw;
            }
        }

        public void Stop()
        {
            if (_monitor != null)
            {
                _monitor.Cancel();
                _monitor.CardInserted -= OnCardInserted;
                _monitor.MonitorException -= OnMonitorException;
                _monitor.Dispose();
                _monitor = null;
            }

            IsMonitoring = false;
            _currentReaderName = null;
            StatusChanged?.Invoke(this, "停止しました");
        }

        private void OnCardInserted(object sender, CardStatusEventArgs e)
        {
            try
            {
                var (uid, data) = ReadCardData(e.ReaderName);
                if (!string.IsNullOrEmpty(uid))
                {
                    CardRead?.Invoke(this, new CardReadEventArgs(uid, data ?? string.Empty));
                }
            }
            catch (Exception ex)
            {
                ReaderError?.Invoke(this, new ReaderErrorEventArgs($"読み取りエラー: {ex.Message}"));
            }
        }

        private void OnMonitorException(object sender, PCSCException exception)
        {
            ReaderError?.Invoke(this, new ReaderErrorEventArgs($"監視エラー: {exception.Message}"));
            Stop();
        }

        private (string? uid, string? data) ReadCardData(string readerName)
        {
            using var context = ContextFactory.Instance.Establish(SCardScope.System);
            using var reader = context.ConnectReader(readerName, SCardShareMode.Shared, SCardProtocol.Any);

            // UID取得
            var uidApdu = new byte[] { 0xFF, 0xCA, 0x00, 0x00, 0x00 };
            var receiveBuffer = new byte[256];
            var receivedBytes = reader.Transmit(uidApdu, receiveBuffer);

            string? uid = null;
            if (receivedBytes >= 2)
            {
                var sw1 = receiveBuffer[receivedBytes - 2];
                var sw2 = receiveBuffer[receivedBytes - 1];

                if (sw1 == 0x90 && sw2 == 0x00)
                {
                    var uidLength = receivedBytes - 2;
                    uid = BitConverter.ToString(receiveBuffer, 0, uidLength).Replace("-", "");
                }
            }

            // データブロック読み取り (ブロック4から16バイト読み取り)
            string? data = null;
            try
            {
                var dataApdu = new byte[] { 0xFF, 0xB0, 0x00, 0x04, 0x10 }; // ブロック4から16バイト
                var dataBuffer = new byte[256];
                var dataReceivedBytes = reader.Transmit(dataApdu, dataBuffer);

                if (dataReceivedBytes >= 2)
                {
                    var sw1 = dataBuffer[dataReceivedBytes - 2];
                    var sw2 = dataBuffer[dataReceivedBytes - 1];

                    if (sw1 == 0x90 && sw2 == 0x00)
                    {
                        var dataLength = dataReceivedBytes - 2;
                        data = BitConverter.ToString(dataBuffer, 0, dataLength).Replace("-", "");
                    }
                }
            }
            catch
            {
                // データ読み取りに失敗した場合は空文字列
                data = string.Empty;
            }

            return (uid, data);
        }

        public void Dispose()
        {
            Stop();
        }
    }

    public class CardReadEventArgs : EventArgs
    {
        public string Uid { get; }
        public string Data { get; }

        public CardReadEventArgs(string uid, string data)
        {
            Uid = uid;
            Data = data;
        }
    }

    public class ReaderErrorEventArgs : EventArgs
    {
        public string ErrorMessage { get; }

        public ReaderErrorEventArgs(string errorMessage)
        {
            ErrorMessage = errorMessage;
        }
    }
}
