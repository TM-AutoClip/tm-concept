namespace TMConcept.Engines.Engines;

/// <summary>The app's template helper files written into an engine project next to the model's code (the model cannot change them).</summary>
public interface ITemplateHelpers
{
    /// <summary>HyperFrames: <c>tm.js</c>, loaded after <c>window.INPUT</c> and before <c>scene.js</c>; defines <c>window.TM</c>.</summary>
    string HyperFramesScript { get; }

    /// <summary>Remotion: <c>src/tm.tsx</c> (<c>import {tmColor, tmFont, TmTitle} from './tm';</c>).</summary>
    string RemotionHelpers { get; }

    /// <summary>Revideo: <c>src/tm.ts</c> (<c>import {tmColor, tmFont} from './tm';</c>).</summary>
    string RevideoHelpers { get; }

    /// <summary>Three.js: <c>tm3.js</c>, loaded after three.js and before the model's file; defines <c>window.TM3</c>.</summary>
    string ThreeScript { get; }
}
