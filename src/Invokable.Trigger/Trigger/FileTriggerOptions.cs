namespace Invokable.Trigger;

/// <summary>The options of the file trigger.</summary>
/// <param name="Directory">The directory the trigger watches.</param>
/// <param name="Pattern">The file name pattern the trigger watches; the default watches every file.</param>
public sealed record FileTriggerOptions(string Directory, string Pattern);
