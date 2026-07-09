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

namespace Google.OrTools.MathOpt
{
    internal static class NativeMethods
    {
        internal const string NativeLibName = "google-ortools-native";

        [DllImport(NativeLibName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MathOptNewInterrupter")]
        internal static extern IntPtr MathOptNewInterrupter();

        [DllImport(NativeLibName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MathOptFreeInterrupter")]
        internal static extern void MathOptFreeInterrupter(IntPtr interrupter);

        [DllImport(NativeLibName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MathOptInterrupt")]
        internal static extern void MathOptInterrupt(IntPtr interrupter);

        [DllImport(NativeLibName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MathOptIsInterrupted")]
        internal static extern int MathOptIsInterrupted(IntPtr interrupter);

        [DllImport(NativeLibName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MathOptSolveWithParameters")]
        internal static extern int MathOptSolveWithParameters(
            byte[] model,
            UIntPtr modelSize,
            int solverType,
            byte[] initializer,
            UIntPtr initializerSize,
            byte[] parameters,
            UIntPtr parametersSize,
            byte[] modelParameters,
            UIntPtr modelParametersSize,
            IntPtr interrupter,
            out IntPtr solveResult,
            out UIntPtr solveResultSize,
            out IntPtr statusMsg);

        [DllImport(NativeLibName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MathOptNewSolver")]
        internal static extern int MathOptNewSolver(
            byte[] model,
            UIntPtr modelSize,
            int solverType,
            byte[] initializer,
            UIntPtr initializerSize,
            out IntPtr solver,
            out IntPtr statusMsg);

        [DllImport(NativeLibName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MathOptFreeSolver")]
        internal static extern void MathOptFreeSolver(IntPtr solver);

        [DllImport(NativeLibName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MathOptSolverSolve")]
        internal static extern int MathOptSolverSolve(
            IntPtr solver,
            byte[] parameters,
            UIntPtr parametersSize,
            byte[] modelParameters,
            UIntPtr modelParametersSize,
            IntPtr interrupter,
            out IntPtr solveResult,
            out UIntPtr solveResultSize,
            out IntPtr statusMsg);

        [DllImport(NativeLibName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MathOptSolverUpdate")]
        internal static extern int MathOptSolverUpdate(
            IntPtr solver,
            byte[] modelUpdate,
            UIntPtr modelUpdateSize,
            out int didUpdate,
            out IntPtr statusMsg);

        [DllImport(NativeLibName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "MathOptFree")]
        internal static extern void MathOptFree(IntPtr ptr);
    }
}
