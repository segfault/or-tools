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
    public sealed class IncrementalSolver : IDisposable
    {
        private readonly Model _model;
        private readonly SolverTypeProto _solverType;
        private readonly SolverInitializerProto _initializer;
        private IntPtr _solver;
        private ModelProto _lastSyncedModel;
        private bool _disposed;

        public IncrementalSolver(Model model, SolverTypeProto solverType, SolverInitializerProto initializer = null)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _solverType = solverType;
            _initializer = initializer?.Clone() ?? new SolverInitializerProto();
            _lastSyncedModel = _model.ExportModel();
            CreateNativeSolver(_lastSyncedModel);
        }

        public bool Update()
        {
            ThrowIfDisposed();
            var current = _model.ExportModel();
            var update = Model.CreateUpdate(_lastSyncedModel, current);
            if (!HasUpdateChanges(update))
            {
                _lastSyncedModel = current;
                return true;
            }

            var updateBytes = update.ToByteArray();
            IntPtr statusMsgPtr = IntPtr.Zero;
            int didUpdate;
            var statusCode = NativeMethods.MathOptSolverUpdate(
                _solver,
                updateBytes,
                (UIntPtr)updateBytes.Length,
                out didUpdate,
                out statusMsgPtr);

            if (statusCode != 0)
            {
                throw Solver.CreateNativeException(statusCode, statusMsgPtr);
            }

            if (didUpdate == 0)
            {
                NativeMethods.MathOptFreeSolver(_solver);
                _solver = IntPtr.Zero;
                CreateNativeSolver(current);
            }

            _lastSyncedModel = current;
            return didUpdate != 0;
        }

        public SolveResult Solve(SolveOptions options = null)
        {
            ThrowIfDisposed();
            Update();
            options ??= new SolveOptions();

            IntPtr solveResultPtr = IntPtr.Zero;
            UIntPtr solveResultSize = UIntPtr.Zero;
            IntPtr statusMsgPtr = IntPtr.Zero;

            var parameterBytes = options.Parameters.ToByteArray();
            var modelParameterBytes = options.ModelParameters.ToByteArray();
            var statusCode = NativeMethods.MathOptSolverSolve(
                _solver,
                parameterBytes,
                (UIntPtr)parameterBytes.Length,
                modelParameterBytes,
                (UIntPtr)modelParameterBytes.Length,
                options.Interrupter?.Pointer ?? IntPtr.Zero,
                out solveResultPtr,
                out solveResultSize,
                out statusMsgPtr);

            return new SolveResult(_model, Solver.ParseSolveResult(statusCode, solveResultPtr, solveResultSize, statusMsgPtr));
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            if (_solver != IntPtr.Zero)
            {
                NativeMethods.MathOptFreeSolver(_solver);
                _solver = IntPtr.Zero;
            }
            _disposed = true;
            GC.SuppressFinalize(this);
        }

        ~IncrementalSolver()
        {
            Dispose();
        }

        private void CreateNativeSolver(ModelProto modelProto)
        {
            var modelBytes = modelProto.ToByteArray();
            var initializerBytes = _initializer.ToByteArray();
            IntPtr statusMsgPtr = IntPtr.Zero;
            var statusCode = NativeMethods.MathOptNewSolver(
                modelBytes,
                (UIntPtr)modelBytes.Length,
                (int)_solverType,
                initializerBytes,
                (UIntPtr)initializerBytes.Length,
                out _solver,
                out statusMsgPtr);
            if (statusCode != 0)
            {
                throw Solver.CreateNativeException(statusCode, statusMsgPtr);
            }
            if (_solver == IntPtr.Zero)
            {
                throw new InvalidOperationException("MathOpt failed to create an incremental solver.");
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(IncrementalSolver));
            }
        }

        private static bool HasUpdateChanges(ModelUpdateProto update)
        {
            return update.DeletedVariableIds.Count > 0
                || update.DeletedLinearConstraintIds.Count > 0
                || update.VariableUpdates.LowerBounds.Ids.Count > 0
                || update.VariableUpdates.UpperBounds.Ids.Count > 0
                || update.VariableUpdates.Integers.Ids.Count > 0
                || update.LinearConstraintUpdates.LowerBounds.Ids.Count > 0
                || update.LinearConstraintUpdates.UpperBounds.Ids.Count > 0
                || update.NewVariables.Ids.Count > 0
                || update.NewLinearConstraints.Ids.Count > 0
                || update.ObjectiveUpdates.HasDirectionUpdate
                || update.ObjectiveUpdates.HasOffsetUpdate
                || update.ObjectiveUpdates.LinearCoefficients.Ids.Count > 0
                || update.LinearConstraintMatrixUpdates.RowIds.Count > 0;
        }
    }
}
