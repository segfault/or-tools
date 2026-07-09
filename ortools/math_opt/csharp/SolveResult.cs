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

namespace Google.OrTools.MathOpt
{
    public sealed class SolveResult
    {
        private readonly Dictionary<long, double> _firstSolutionValues = new Dictionary<long, double>();

        internal SolveResult(Model model, SolveResultProto proto)
        {
            Model = model;
            Proto = proto;
            if (proto.Solutions.Count > 0 && proto.Solutions[0].PrimalSolution != null)
            {
                var values = proto.Solutions[0].PrimalSolution.VariableValues;
                for (var i = 0; i < values.Ids.Count; ++i)
                {
                    _firstSolutionValues[values.Ids[i]] = values.Values[i];
                }
            }
        }

        public Model Model { get; }

        public SolveResultProto Proto { get; }

        public TerminationProto Termination => Proto.Termination;

        public double ObjectiveValue
        {
            get
            {
                if (Proto.Solutions.Count == 0 || Proto.Solutions[0].PrimalSolution == null)
                {
                    throw new InvalidOperationException("No primal solution is available.");
                }
                return Proto.Solutions[0].PrimalSolution.ObjectiveValue;
            }
        }

        public double GetValue(Variable variable)
        {
            if (variable == null)
            {
                throw new ArgumentNullException(nameof(variable));
            }
            if (!ReferenceEquals(variable.Model, Model))
            {
                throw new ArgumentException("Variable belongs to a different model.", nameof(variable));
            }
            if (!_firstSolutionValues.TryGetValue(variable.Id, out var value))
            {
                throw new KeyNotFoundException($"No value available for variable {variable.Id}.");
            }
            return value;
        }

        public bool TryGetValue(Variable variable, out double value)
        {
            value = default;
            if (variable == null || !ReferenceEquals(variable.Model, Model))
            {
                return false;
            }
            return _firstSolutionValues.TryGetValue(variable.Id, out value);
        }
    }
}
