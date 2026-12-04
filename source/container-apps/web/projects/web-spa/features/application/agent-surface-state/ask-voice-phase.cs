#region Purpose
// The Ask composer's microphone: idle, recording, transcribing, or failed.
#endregion

#region Design
// Recording keeps the stop control usable while a turn streams or an approval card is waiting.
// Error keeps the clip only when another send might succeed: a transport failure, 429, or 5xx.
// A refusal of this clip clears it, so the next press records. An insert failure keeps the
// transcript instead of the clip.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public enum AskVoicePhase
{
  Idle = 0,

  Recording = 1,

  Transcribing = 2,

  Error = 3
}
