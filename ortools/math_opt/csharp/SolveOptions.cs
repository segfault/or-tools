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
using System.Collections.Generic;
using System.Linq;

namespace Google.OrTools.MathOpt
{
    public sealed class SolveOptions
    {
        public SolveParametersProto Parameters { get; } = new SolveParametersProto();

        public ModelSolveParametersProto ModelParameters { get; } = new ModelSolveParametersProto();

        public SolverInitializerProto Initializer { get; } = new SolverInitializerProto();

        public Interrupter Interrupter { get; set; }

        public void AddSolutionHint(IEnumerable<KeyValuePair<Variable, double>> variableValues)
        {
            if (variableValues == null)
            {
                throw new ArgumentNullException(nameof(variableValues));
            }
            var hint = new SolutionHintProto
            {
                VariableValues = new SparseDoubleVectorProto(),
            };
            foreach (var pair in variableValues.OrderBy(pair => pair.Key.Id))
            {
                hint.VariableValues.Ids.Add(pair.Key.Id);
                hint.VariableValues.Values.Add(pair.Value);
            }
            ModelParameters.SolutionHints.Add(hint);
        }
    }
}
