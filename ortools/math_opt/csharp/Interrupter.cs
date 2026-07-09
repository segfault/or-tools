// Copyright 2010-2025 Google LLC
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System;

namespace Google.OrTools.MathOpt
{
    public sealed class Interrupter : IDisposable
    {
        internal IntPtr Pointer { get; private set; }
        private bool _disposed;

        public Interrupter()
        {
            Pointer = NativeMethods.MathOptNewInterrupter();
            if (Pointer == IntPtr.Zero)
            {
                throw new InvalidOperationException("Failed to create MathOptInterrupter.");
            }
        }

        public bool IsInterrupted
        {
            get
            {
                ThrowIfDisposed();
                return NativeMethods.MathOptIsInterrupted(Pointer) != 0;
            }
        }

        public void Interrupt()
        {
            ThrowIfDisposed();
            NativeMethods.MathOptInterrupt(Pointer);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            NativeMethods.MathOptFreeInterrupter(Pointer);
            Pointer = IntPtr.Zero;
            _disposed = true;
            GC.SuppressFinalize(this);
        }

        ~Interrupter()
        {
            Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(Interrupter));
            }
        }
    }
}
