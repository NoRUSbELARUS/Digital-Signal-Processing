using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;
using SynthApp.Domain.Model;
using SynthApp.Domain.Repository;

namespace SynthApp.Presentation;

public sealed class MainViewModel : ViewModelBase
{
    private readonly ISignalRepository _repo;
    private UiState _state;
    private int _nextId = 1;
    private CancellationTokenSource? _synthCts;

    public MainViewModel(ISignalRepository repo)
    {
        _repo = repo;
        _state = UiState.Initial(repo.SampleRate);

        AddRowCommand = new RelayCommand(_ => AddRow());
        RemoveRowCommand = new RelayCommand(p => RemoveRow((int)p!));
        UpdateRowCommand = new RelayCommand(p => UpdateRow((SignalRow)p!));
        AddModulationCommand = new RelayCommand(p => AddModulation((int)p!));
        RemoveModulationCommand = new RelayCommand(p => RemoveModulation((int)p!));
        SetSecondsCommand = new RelayCommand(p => SetSeconds((double)p!));
        SetWindowMsCommand = new RelayCommand(p => SetWindowMs((double)p!));
        SetStartMsCommand = new RelayCommand(p => SetStartMs((double)p!));
        TogglePlayCommand = new RelayCommand(_ => TogglePlay());

        _repo.IsPlayingChanged += (_, _) => Update(s => s with { IsPlaying = _repo.IsPlaying });

        SyncRows();
        _ = ResynthesizeAsync();
    }

    public UiState State
    {
        get => _state;
        private set { _state = value; OnPropertyChanged(); }
    }

    public ObservableCollection<RowItem> Rows { get; } = new();

    public ICommand AddRowCommand { get; }
    public ICommand RemoveRowCommand { get; }
    public ICommand UpdateRowCommand { get; }
    public ICommand AddModulationCommand { get; }
    public ICommand RemoveModulationCommand { get; }
    public ICommand SetSecondsCommand { get; }
    public ICommand SetWindowMsCommand { get; }
    public ICommand SetStartMsCommand { get; }
    public ICommand TogglePlayCommand { get; }

    private void AddRow() => ChangeRows(rows => rows.Append(new SignalRow(Id: _nextId++)).ToList());

    private void RemoveRow(int id) =>
        ChangeRows(rows => rows.Count > 1 ? rows.Where(r => r.Id != id).ToList() : rows);

    private void UpdateRow(SignalRow row) =>
        ChangeRows(rows => rows.Select(r => r.Id == row.Id ? row : r).ToList());

    private void AddModulation(int id) =>
        ChangeRows(rows => rows.Select(r => r.Id == id ? r with { Mod = new Modulation() } : r).ToList());

    private void RemoveModulation(int id) =>
        ChangeRows(rows => rows.Select(r => r.Id == id ? r with { Mod = null } : r).ToList());

    private void SetSeconds(double v)
    {
        Update(s => s with { Seconds = v, WindowMs = Math.Min(s.WindowMs, v * 1000) });
        _ = ResynthesizeAsync();
    }

    private void SetWindowMs(double v) => Update(s => s with { WindowMs = v });

    private void SetStartMs(double v) => Update(s => s with { StartMs = v });

    private void TogglePlay()
    {
        if (State.IsPlaying) _repo.Stop();
        else _repo.Play(State.Samples);
    }

    public async Task SaveWavAsync(string path)
    {
        try
        {
            await _repo.SaveWavAsync(State.Samples, path);
        }
        catch (Exception e)
        {
            Update(s => s with { Error = $"Не удалось сохранить WAV: {e.Message}" });
        }
    }

    public async Task ImportWavAsync(string path)
    {
        try
        {
            float[] data = await _repo.LoadWavAsync(path);
            double seconds = Math.Clamp((double)data.Length / _repo.SampleRate, 0.5, 10.0);

            var row = new SignalRow(
                Id: _nextId++, Wave: Wave.File, Amp: 0.8,
                Samples: data, FileName: Path.GetFileName(path));

            Update(s => s with
            {
                WindowMs = Math.Min(s.WindowMs, seconds * 1000),
                StartMs = 0,
                Rows = new[] { row },
                Seconds = seconds,
                Error = null,
            });
            await ResynthesizeAsync();
        }
        catch (Exception e)
        {
            Update(s => s with { Error = $"Не удалось открыть WAV: {e.Message}" });
        }
    }

    public void OnCleared()
    {
        _repo.Stop();
        _synthCts?.Cancel();
    }

    private void ChangeRows(Func<IReadOnlyList<SignalRow>, IReadOnlyList<SignalRow>> f)
    {
        Update(s => s with { Rows = f(s.Rows) });
        _ = ResynthesizeAsync();
    }

    private static UiState ClampStart(UiState s) => s with { StartMs = Math.Clamp(s.StartMs, 0, s.MaxStartMs) };

    private void Update(Func<UiState, UiState> f)
    {
        State = ClampStart(f(State));
        SyncRows();
    }

    private void SyncRows()
    {
        var rows = State.Rows;

        for (int i = Rows.Count - 1; i >= 0; i--)
            if (rows.All(r => r.Id != Rows[i].Row.Id)) Rows.RemoveAt(i);

        for (int index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            var item = Rows.FirstOrDefault(x => x.Row.Id == row.Id);
            if (item is null)
            {
                Rows.Insert(index, new RowItem(row));
                continue;
            }
            item.Row = row;
            int current = Rows.IndexOf(item);
            if (current != index) Rows.Move(current, index);
        }

        foreach (var item in Rows) item.CanRemove = rows.Count > 1;
    }

    private async Task ResynthesizeAsync()
    {
        _synthCts?.Cancel();
        var cts = new CancellationTokenSource();
        _synthCts = cts;

        var s = State;
        try
        {
            float[] output = await _repo.SynthesizeAsync(s.Rows, s.Seconds, cts.Token);
            if (!cts.IsCancellationRequested)
                Update(st => st with { Samples = output });
        }
        catch (OperationCanceledException)
        {
            // Устаревший расчёт — его уже заменил более свежий.
        }
    }
}
