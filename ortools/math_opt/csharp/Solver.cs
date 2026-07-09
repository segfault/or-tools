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
using System.Runtime.InteropServices;
using Google.Protobuf;

namespace Google.OrTools.MathOpt
{
    public static class Solver
    {
        public static SolveResult Solve(Model model, SolverTypeProto solverType, SolveOptions options = null)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            options ??= new SolveOptions();
            var modelProto = model.ExportModel();
            return new SolveResult(
                model,
                SolveCore(
                    modelProto.ToByteArray(),
                    solverType,
                    options.Initializer.ToByteArray(),
                    options.Parameters.ToByteArray(),
                    options.ModelParameters.ToByteArray(),
                    options.Interrupter));
        }

        internal static SolveResultProto SolveCore(
            byte[] modelBytes,
            SolverTypeProto solverType,
            byte[] initializerBytes,
            byte[] parameterBytes,
            byte[] modelParameterBytes,
            Interrupter interrupter)
        {
            IntPtr solveResultPtr = IntPtr.Zero;
            UIntPtr solveResultSize = UIntPtr.Zero;
            IntPtr statusMsgPtr = IntPtr.Zero;

            var statusCode = NativeMethods.MathOptSolveWithParameters(
                modelBytes,
                (UIntPtr)modelBytes.Length,
                (int)solverType,
                initializerBytes,
                (UIntPtr)initializerBytes.Length,
                parameterBytes,
                (UIntPtr)parameterBytes.Length,
                modelParameterBytes,
                (UIntPtr)modelParameterBytes.Length,
                interrupter?.Pointer ?? IntPtr.Zero,
                out solveResultPtr,
                out solveResultSize,
                out statusMsgPtr);

            return ParseSolveResult(statusCode, solveResultPtr, solveResultSize, statusMsgPtr);
        }

        internal static SolveResultProto ParseSolveResult(
            int statusCode,
            IntPtr solveResultPtr,
            UIntPtr solveResultSize,
            IntPtr statusMsgPtr)
        {
            if (statusCode != 0)
            {
                throw CreateNativeException(statusCode, statusMsgPtr);
            }

            try
            {
                if (solveResultPtr == IntPtr.Zero)
                {
                    throw new InvalidOperationException("MathOpt solve succeeded but returned a null result.");
                }
                var resultBytes = new byte[checked((int)solveResultSize)];
                Marshal.Copy(solveResultPtr, resultBytes, 0, resultBytes.Length);
                return SolveResultProto.Parser.ParseFrom(resultBytes);
            }
            finally
            {
                if (statusMsgPtr != IntPtr.Zero)
                {
                    NativeMethods.MathOptFree(statusMsgPtr);
                }
                if (solveResultPtr != IntPtr.Zero)
                {
                    NativeMethods.MathOptFree(solveResultPtr);
                }
            }
        }

        internal static Exception CreateNativeException(int statusCode, IntPtr statusMsgPtr)
        {
            try
            {
                var message = statusMsgPtr == IntPtr.Zero
                    ? "Unknown error"
                    : Marshal.PtrToStringAnsi(statusMsgPtr) ?? "Unknown error";
                return new InvalidOperationException($"MathOpt failed with status code {statusCode}: {message}");
            }
            finally
            {
                if (statusMsgPtr != IntPtr.Zero)
                {
                    NativeMethods.MathOptFree(statusMsgPtr);
                }
            }
        }
    }
}
