namespace Lmc.Core;

/// <summary>Any assembler or emulator error. The message is meant to be shown to the user as is.</summary>
public class LmcException(string message) : Exception(message);
