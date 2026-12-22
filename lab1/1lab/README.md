# Генератор сигналов (WPF, .NET 8, NAudio)

Порт Kotlin/Compose-проекта `synth` на C#/WPF. Архитектура та же: domain → data → presentation.

Запуск: `dotnet run` в этой папке или открыть `Synth.csproj` в Rider / Visual Studio. NAudio подтянется из NuGet сам.

| Kotlin | C# |
|---|---|
| `domain/model/Models.kt` | `Domain/Model/Models.cs` |
| `domain/repository/SignalRepository.kt` | `Domain/Repository/ISignalRepository.cs` |
| `data/synth/Synthesizer.kt` | `Data/Synth/Synthesizer.cs` |
| `data/audio/AudioPlayer.kt` (javax.sound) | `Data/Audio/AudioPlayer.cs` (NAudio `WaveOutEvent`) |
| `data/repository/SignalRepositoryImpl.kt` | `Data/Repository/SignalRepository.cs` (NAudio `AudioFileReader`, `WaveFileWriter`) |
| `presentation/MainViewModel.kt` (+ `UiState`) | `Presentation/MainViewModel.cs`, `UiState.cs` |
| `presentation/ui/MainScreen.kt` | `Presentation/Ui/MainWindow.xaml(.cs)` |
| `presentation/ui/Panels.kt` | `CarrierPanel`, `ModPanel` |
| `presentation/ui/Components.kt` | `ParamSlider`, `ScopeView`, стили в `Theme.xaml` |
| `Main.kt` | `App.xaml.cs` |
