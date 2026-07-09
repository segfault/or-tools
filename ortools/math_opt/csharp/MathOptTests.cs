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

using System.Collections.Generic;
using Google.OrTools.MathOpt;
using Xunit;

namespace Google.OrTools.Tests
{
    public class MathOptTest
    {
        [Fact]
        public void SolveSimpleLinearModel()
        {
            var model = new Model("simple_lp");
            var x = model.AddVariable(lb: 0.0, ub: 5.0, name: "x");
            model.Maximize(2.0 * x);

            var result = Solver.Solve(model, SolverTypeProto.SolverTypeGlop);

            Assert.Equal(TerminationReasonProto.TerminationReasonOptimal, result.Termination.Reason);
            Assert.Equal(10.0, result.ObjectiveValue, 6);
            Assert.Equal(5.0, result.GetValue(x), 6);
        }

        [Fact]
        public void IncrementalSolverReflectsModelChanges()
        {
            var model = new Model("incremental_lp");
            var x = model.AddVariable(lb: 0.0, ub: 5.0, name: "x");
            var c = model.AddLinearConstraint(x <= 5.0, "cap");
            model.Maximize(x);

            using var solver = new IncrementalSolver(model, SolverTypeProto.SolverTypeGlop);
            var first = solver.Solve();
            Assert.Equal(5.0, first.GetValue(x), 6);

            c.UpperBound = 3.0;
            var second = solver.Solve();
            Assert.Equal(TerminationReasonProto.TerminationReasonOptimal, second.Termination.Reason);
            Assert.Equal(3.0, second.GetValue(x), 6);
        }

        [Fact]
        public void SolveAcceptsSolutionHint()
        {
            var model = new Model("hinted_mip");
            var x = model.AddBinaryVariable("x");
            var y = model.AddBinaryVariable("y");
            model.AddLinearConstraint(x + y <= 1.0, "cap");
            model.Maximize(2.0 * x + y);

            var options = new SolveOptions();
            options.Parameters.SolutionLimit = 1;
            options.AddSolutionHint(new Dictionary<Variable, double>
            {
                [x] = 1.0,
                [y] = 0.0,
            });

            var result = Solver.Solve(model, SolverTypeProto.SolverTypeCpSat, options);

            Assert.True(
                result.Termination.Reason == TerminationReasonProto.TerminationReasonOptimal ||
                result.Termination.Reason == TerminationReasonProto.TerminationReasonFeasible);
            Assert.Equal(1.0, result.GetValue(x), 6);
            Assert.Equal(0.0, result.GetValue(y), 6);
        }

        [Fact]
        public void InterrupterTracksState()
        {
            using var interrupter = new Interrupter();
            Assert.False(interrupter.IsInterrupted);
            interrupter.Interrupt();
            Assert.True(interrupter.IsInterrupted);
        }
    }
}
