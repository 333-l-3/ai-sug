using System;
using System.Collections.Generic;

namespace FocusSense.Core.Suggesting
{
    public enum PromptMode { RuleLed, Hybrid, AiLed }

    public class Thresholds
    {
        public double RuleLed { get; set; }
        public double Hybrid { get; set; }
        public double Gap { get; set; }
    }

    public class SignalDef
    {
        public string Id { get; set; }
        public string Tag { get; set; }
        public string Pattern { get; set; }
        public string[] Sources { get; set; }
        public double Strength { get; set; }
    }

    public class WeightsConfig
    {
        public Dictionary<string, double> Sources { get; set; }
        public Dictionary<string, double> Recency { get; set; }
        public List<SignalDef> Signals { get; set; }
        public Thresholds Thresholds { get; set; }
        public int MaxEvidence { get; set; }
        public int ContextWindowLines { get; set; }
        public double CorroborationBonus { get; set; }
    }

    public class Evidence
    {
        public string SignalId { get; set; }
        public string Tag { get; set; }
        public string Source { get; set; }
        public string Snippet { get; set; }
        public double SourceWeight { get; set; }
        public double Strength { get; set; }
        public double Recency { get; set; }
        public double Score { get; set; }
        public int Index { get; set; }
    }

    public class RankResult
    {
        public List<Evidence> Ranked { get; set; }
        public string TopTag { get; set; }
        public string SecondTag { get; set; }
        public double TopScore { get; set; }
        public double Gap { get; set; }
        public PromptMode Mode { get; set; }
        public bool HasSignal { get; set; }
    }
}
