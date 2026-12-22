using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using SignalLab2.Data.Dsp;
using SignalLab2.Domain.Model;
using SignalLab2.Domain.Repository;

namespace SignalLab2.Presentation;

public sealed class MainViewModel : ViewModelBase
{
    private readonly ISignalRepository _repo;
    private readonly DspPipelineService _dsp = new();
    private UiState _state;
    private int _nextId = 1;
    private CancellationTokenSource? _synthCts;
    private CancellationTokenSource? _dspCts;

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
        SetStartMsCommand = new RelayCommand(p => SetStartMs((double)p!));

        PlayOriginalCommand = new RelayCommand(_ => TogglePlaySource(AudioSourceKind.Original));
        PlayReconstructedCommand = new RelayCommand(_ => TogglePlaySource(AudioSourceKind.Reconstructed));
        PlayFilteredCommand = new RelayCommand(_ => TogglePlaySource(AudioSourceKind.Filtered));
        StopAudioCommand = new RelayCommand(_ => _repo.Stop());

        _repo.IsPlayingChanged += (_, _) =>
        {
            if (!_repo.IsPlaying)
                Update(s => s with { IsPlaying = false, PlayingSource = null });
            else
                Update(s => s with { IsPlaying = true });
        };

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
    public ICommand SetStartMsCommand { get; }

    public ICommand PlayOriginalCommand { get; }
    public ICommand PlayReconstructedCommand { get; }
    public ICommand PlayFilteredCommand { get; }
    public ICommand StopAudioCommand { get; }

    public void SetWindowSize(int windowSize)
    {
        if (State.WindowSize == windowSize) return;
        Update(s => s with { WindowSize = windowSize });
        _ = RunDspAsync();
    }

    public void SetTransformMethod(TransformMethod method)
    {
        if (State.Method == method) return;
        Update(s => s with { Method = method });
        _ = RunDspAsync();
    }

    public void SetFilter(FilterParameters filter)
    {
        if (State.Filter == filter) return;
        Update(s => s with { Filter = filter });
        _ = RunDspAsync();
    }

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
        Update(s => s with { Seconds = v });
        _ = ResynthesizeAsync();
    }

    private void SetStartMs(double v)
    {
        Update(s => s with { StartMs = v });
        _ = RunDspAsync();
    }

    private void TogglePlaySource(AudioSourceKind source)
    {
        if (State.IsPlaying && State.PlayingSource == source)
        {
            _repo.Stop();
            return;
        }

        float[]? samplesToPlay = source switch
        {
            AudioSourceKind.Original => State.Samples,
            AudioSourceKind.Reconstructed => BuildReconstructedAudio(),
            AudioSourceKind.Filtered => ToFloatArray(State.Analysis?.FilteredFullSignal),
            _ => null
        };

        if (samplesToPlay is null || samplesToPlay.Length == 0)
            return;

        Update(s => s with { PlayingSource = source });
        _repo.Play(samplesToPlay);
    }

    private float[]? BuildReconstructedAudio()
    {
        var rec = State.Analysis?.ReconstructedSignal;
        if (rec is null || rec.Length == 0) return null;

        // Tile the reconstructed analysis window to match the signal duration so it's clearly audible.
        int targetLen = Math.Max(rec.Length, State.Samples.Length);
        var audio = new float[targetLen];
        for (int i = 0; i < targetLen; i++)
            audio[i] = (float)rec[i % rec.Length];
        return audio;
    }

    private static float[]? ToFloatArray(double[]? source)
    {
        if (source is null || source.Length == 0) return null;
        var result = new float[source.Length];
        for (int i = 0; i < source.Length; i++)
            result[i] = (float)source[i];
        return result;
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
        _dspCts?.Cancel();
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
            {
                Update(st => st with { Samples = output, Error = null });
                await RunDspAsync();
            }
        }
        catch (OperationCanceledException)
        {
            // Replaced by newer synthesis request.
        }
    }

    private async Task RunDspAsync()
    {
        _dspCts?.Cancel();
        var cts = new CancellationTokenSource();
        _dspCts = cts;

        var s = State;
        if (s.Samples.Length == 0) return;

        int startSample = (int)(s.StartMs / 1000.0 * s.SampleRate);
        Update(st => st with { IsAnalyzing = true });

        try
        {
            DspAnalysisResult result = await Task.Run(
                () => _dsp.Analyze(s.Samples, s.SampleRate, s.WindowSize, startSample, s.Method, s.Filter, cts.Token),
                cts.Token);

            if (!cts.IsCancellationRequested)
                Update(st => st with { Analysis = result, IsAnalyzing = false, Error = null });
        }
        catch (OperationCanceledException)
        {
            // Replaced by newer analysis request.
        }
        catch (Exception ex)
        {
            if (!cts.IsCancellationRequested)
                Update(st => st with { IsAnalyzing = false, Error = $"Ошибка анализа: {ex.Message}" });
        }
    }
}
