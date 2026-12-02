using System;

namespace ArSandbox.Depth
{
    /// <summary>
    /// Fonte de profundidade. Entrega quadros de 640x480 com a distância em milímetros
    /// (0 = sem leitura naquele ponto).
    /// </summary>
    public interface IDepthSource : IDisposable
    {
        int Width { get; }
        int Height { get; }
        string Name { get; }

        /// <summary>Disparado a cada quadro novo. Pode vir de outra thread.</summary>
        event Action<ushort[]> FrameReady;

        void Start();
        void Stop();
    }
}
