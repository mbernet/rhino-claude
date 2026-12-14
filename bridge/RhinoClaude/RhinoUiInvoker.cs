using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using Rhino;
using RhinoClaude.Core;

namespace RhinoClaude
{
    /// <summary>Ejecuta el trabajo en el hilo de la interfaz de Rhino y espera a que termine.</summary>
    sealed class RhinoUiInvoker : IUiInvoker
    {
        public T Invoke<T>(Func<T> work)
        {
            var result = default(T);
            ExceptionDispatchInfo error = null;
            using (var done = new ManualResetEventSlim(false))
            {
                Action run = () =>
                {
                    try { result = work(); }
                    catch (Exception e) { error = ExceptionDispatchInfo.Capture(e); }
                    finally { done.Set(); }
                };
                RhinoApp.InvokeOnUiThread(run);
                done.Wait();
            }
            error?.Throw();
            return result;
        }
    }
}
