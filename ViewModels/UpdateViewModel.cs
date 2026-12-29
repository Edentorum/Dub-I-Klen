using System.Windows;
using DubIKlen.Models;
using DubIKlen.Services;

namespace DubIKlen.ViewModels;

public sealed class UpdateViewModel : ObservableObject
{
    private readonly UpdateService _service;
    private readonly UpdateInfo _info;

    private string _statusText = string.Empty;
    private bool _isBusy;
    private int _progress;
    private string? _downloadError;
    private string? _downloadedPath;

    public string CurrentVersion { get; }
    public string NewVersion => _info.VersionText;
    public string ReleaseNotes => _info.ReleaseNotes;

    public string StatusText { get => _statusText; private set => SetProperty(ref _statusText, value); }
    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }
    public int Progress { get => _progress; private set => SetProperty(ref _progress, value); }
    public string? DownloadError { get => _downloadError; private set => SetProperty(ref _downloadError, value); }
    public bool DownloadCompleted => _downloadedPath != null;

    public UpdateViewModel(UpdateService service, UpdateInfo info)
    {
        _service = service;
        _info = info;
        CurrentVersion = service.CurrentVersionText;
    }

    public async Task<bool> DownloadAsync(CancellationToken ct = default)
    {
        if (IsBusy) return false;
        if (_downloadedPath != null) return true;

        IsBusy = true;
        DownloadError = null;
        StatusText = "Скачивание обновления...";
        Progress = 0;

        try
        {
            var progress = new Progress<int>(value => Progress = value);
            _downloadedPath = await _service.DownloadUpdateAsync(_info, progress, ct).ConfigureAwait(true);
            Progress = 100;
            StatusText = "Обновление загружено.";
            OnPropertyChanged(nameof(DownloadCompleted));
            return true;
        }
        catch (Exception ex)
        {
            DownloadError = ex.Message;
            StatusText = "Не удалось скачать обновление.";
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void Install(bool restartNow)
    {
        if (_downloadedPath == null) return;
        _service.StartUpdater(_downloadedPath, restartNow);
        if (restartNow)
            Application.Current.Shutdown();
    }
}
