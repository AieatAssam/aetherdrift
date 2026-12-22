using System.Collections.Generic;

namespace Aetherdrift.Core
{
    /// <summary>
    /// An order the screen can put on a button. Blocked is null when it can be given now, else the reason in one plain sentence.
    /// Give it with GameStateManager.Do(offer).
    /// </summary>
    public sealed class Offer
    {
        public string Id = "";
        /// <summary>The place, module, faction or ship it applies to; empty for the Vesper herself.</summary>
        public string Target = "";
        public string Label = "";
        /// <summary>What it costs and gives right now.</summary>
        public string Hint = "";
        public string Blocked;
        public bool UsesAction = true;
        /// <summary>True when giving it now would certainly lose the ship. The screen should say so on the button.</summary>
        public bool Deadly;
        /// <summary>Noise it makes, before cover and a listening probe are counted.</summary>
        internal float Raw;
        public bool Allowed => Blocked == null;
        public override string ToString() => Target == "" ? Id : Id + " " + Target;
    }

    /// <summary>
    /// A rule only some chapters have. The manager asks each one at fixed points of the turn and never knows which it is talking to.
    /// Mechanics keep nothing of their own: all they remember is in GameState, so a save is complete.
    /// </summary>
    public abstract class Mechanic
    {
        protected readonly GameStateManager G;
        protected GameState S => G.State;
        protected ChapterDefinition Def => G.Chapter;

        protected Mechanic(GameStateManager game) { G = game; }

        /// <summary>Fills in this mechanic's part of a new chapter.</summary>
        public virtual void Setup() { }
        /// <summary>The player has ended the turn and nothing has cooled or warmed yet: the signature is what the screen shows.</summary>
        public virtual void TurnCloses() { }
        /// <summary>True when ending the turn now would certainly lose the chapter for a reason of this mechanic's own.</summary>
        public virtual bool EndTurnLoses => false;
        /// <summary>What else ending the turn will do, for the End Turn button. Empty for nothing.</summary>
        public virtual string EndTurnNote => "";
        /// <summary>True when the last turn's end is a win for this mechanic, not a loss.</summary>
        public virtual bool WinsOnTheClock => false;
        /// <summary>The hull has cooled; the turn number has not moved yet. Saturated: the turn ended at full signature.</summary>
        public virtual void EndTurn(bool saturated) { }
        /// <summary>A new turn has begun.</summary>
        public virtual void StartTurn() { }
        /// <summary>Something changed. Last chance to bring what is shown into line.</summary>
        public virtual void Settle() { }

        /// <summary>Cover at a place, or a negative number for no opinion.</summary>
        public virtual float CoverAt(string nodeId) => -1f;
        /// <summary>True when nothing the ship does can be heard by a probe.</summary>
        public virtual bool Hidden => false;
        /// <summary>True when a probe is on the ship and has heard her.</summary>
        public virtual bool Heard => false;
        /// <summary>True for mechanics in which a probe on the ship at signature 100 ends the run.</summary>
        public virtual bool ListensFor100 => false;
        /// <summary>True when a probe is certain to reach the ship next turn if she stays.</summary>
        public virtual bool SureNextTurn => false;
        public virtual bool HiddenNextTurn => false;
        /// <summary>Cover the ship will have next turn where she is, or a negative number if it will not change.</summary>
        public virtual float CoverNextTurn => -1f;
        public virtual float PassiveNoise => 0f;
        /// <summary>Noise this mechanic makes at a place.</summary>
        public virtual float NoiseAt(string nodeId) => 0f;
        /// <summary>Extra share of a harvest at a place.</summary>
        public virtual float YieldBonus(string nodeId) => 0f;
        /// <summary>Turns until a probe may reach the ship: 0 while it is here, -1 if none is known.</summary>
        public virtual int SweepEta => -1;
        public virtual string WhyNotWork(string nodeId) => null;
        public virtual string WhyNotDrift(string nodeId) => null;

        /// <summary>Roe's advice, or null.</summary>
        public virtual string Order => null;
        public virtual void AddOffers(string nodeId, List<Offer> to) { }
        /// <summary>Carries out one of this mechanic's own orders. The manager has already checked that it is allowed.</summary>
        public virtual bool Do(string id, string target) => false;
        /// <summary>A choice on a card was meant for this mechanic.</summary>
        public virtual void Signal(string word) { }
        /// <summary>A card this mechanic writes for itself, or null.</summary>
        public virtual ChapterEventDef Card(string eventId) => null;
        /// <summary>Id of a card this mechanic wants shown now, or null.</summary>
        public virtual string WantsCard => null;
    }
}
