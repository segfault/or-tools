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
    public sealed class Model
    {
        private sealed class VariableData
        {
            public string Name = string.Empty;
            public double LowerBound = double.NegativeInfinity;
            public double UpperBound = double.PositiveInfinity;
            public bool IsInteger;
        }

        private sealed class LinearConstraintData
        {
            public string Name = string.Empty;
            public double LowerBound = double.NegativeInfinity;
            public double UpperBound = double.PositiveInfinity;
            public readonly SortedDictionary<long, double> Coefficients = new SortedDictionary<long, double>();
        }

        private readonly List<VariableData> _variables = new List<VariableData>();
        private readonly List<LinearConstraintData> _linearConstraints = new List<LinearConstraintData>();
        private readonly SortedDictionary<long, double> _objectiveCoefficients = new SortedDictionary<long, double>();
        private bool _maximize;
        private double _objectiveOffset;

        public Model(string name = "")
        {
            Name = name ?? string.Empty;
        }

        public string Name { get; set; }

        public Variable AddVariable(double lb = double.NegativeInfinity,
                                    double ub = double.PositiveInfinity,
                                    bool isInteger = false,
                                    string name = "")
        {
            var id = _variables.Count;
            _variables.Add(new VariableData
            {
                LowerBound = lb,
                UpperBound = ub,
                IsInteger = isInteger,
                Name = name ?? string.Empty,
            });
            return new Variable(this, id);
        }

        public Variable AddIntegerVariable(double lb = double.NegativeInfinity,
                                           double ub = double.PositiveInfinity,
                                           string name = "")
        {
            return AddVariable(lb, ub, true, name);
        }

        public Variable AddBinaryVariable(string name = "")
        {
            return AddVariable(0.0, 1.0, true, name);
        }

        public LinearConstraint AddLinearConstraint(BoundedLinearExpression boundedExpression,
                                                    string name = "")
        {
            if (boundedExpression == null)
            {
                throw new ArgumentNullException(nameof(boundedExpression));
            }
            ValidateExpression(boundedExpression.Expression);
            var id = _linearConstraints.Count;
            var data = new LinearConstraintData
            {
                LowerBound = boundedExpression.LowerBound - boundedExpression.Expression.Offset,
                UpperBound = boundedExpression.UpperBound - boundedExpression.Expression.Offset,
                Name = name ?? string.Empty,
            };
            foreach (var pair in boundedExpression.Expression.Coefficients)
            {
                if (pair.Value != 0.0)
                {
                    data.Coefficients[pair.Key.Id] = pair.Value;
                }
            }
            _linearConstraints.Add(data);
            return new LinearConstraint(this, id);
        }

        public void Maximize(LinearExpr expression)
        {
            SetObjective(expression, true);
        }

        public void Minimize(LinearExpr expression)
        {
            SetObjective(expression, false);
        }

        public ModelProto ExportModel()
        {
            var proto = new ModelProto { Name = Name ?? string.Empty };

            proto.Variables = new VariablesProto();
            for (var i = 0; i < _variables.Count; ++i)
            {
                var variable = _variables[i];
                proto.Variables.Ids.Add(i);
                proto.Variables.LowerBounds.Add(variable.LowerBound);
                proto.Variables.UpperBounds.Add(variable.UpperBound);
                proto.Variables.Integers.Add(variable.IsInteger);
                proto.Variables.Names.Add(variable.Name);
            }

            proto.Objective = new ObjectiveProto
            {
                Maximize = _maximize,
                Offset = _objectiveOffset,
                LinearCoefficients = new SparseDoubleVectorProto(),
            };
            foreach (var pair in _objectiveCoefficients)
            {
                proto.Objective.LinearCoefficients.Ids.Add(pair.Key);
                proto.Objective.LinearCoefficients.Values.Add(pair.Value);
            }

            proto.LinearConstraints = new LinearConstraintsProto();
            var matrix = new SparseDoubleMatrixProto();
            for (var row = 0; row < _linearConstraints.Count; ++row)
            {
                var constraint = _linearConstraints[row];
                proto.LinearConstraints.Ids.Add(row);
                proto.LinearConstraints.LowerBounds.Add(constraint.LowerBound);
                proto.LinearConstraints.UpperBounds.Add(constraint.UpperBound);
                proto.LinearConstraints.Names.Add(constraint.Name);
                foreach (var pair in constraint.Coefficients)
                {
                    matrix.RowIds.Add(row);
                    matrix.ColumnIds.Add(pair.Key);
                    matrix.Coefficients.Add(pair.Value);
                }
            }
            proto.LinearConstraintMatrix = matrix;
            return proto;
        }

        internal static ModelUpdateProto CreateUpdate(ModelProto previous, ModelProto current)
        {
            var update = new ModelUpdateProto
            {
                VariableUpdates = new VariableUpdatesProto
                {
                    LowerBounds = new SparseDoubleVectorProto(),
                    UpperBounds = new SparseDoubleVectorProto(),
                    Integers = new SparseBoolVectorProto(),
                },
                LinearConstraintUpdates = new LinearConstraintUpdatesProto
                {
                    LowerBounds = new SparseDoubleVectorProto(),
                    UpperBounds = new SparseDoubleVectorProto(),
                },
                NewVariables = new VariablesProto(),
                NewLinearConstraints = new LinearConstraintsProto(),
                ObjectiveUpdates = new ObjectiveUpdatesProto
                {
                    LinearCoefficients = new SparseDoubleVectorProto(),
                    QuadraticCoefficients = new SparseDoubleMatrixProto(),
                },
                LinearConstraintMatrixUpdates = new SparseDoubleMatrixProto(),
            };

            var previousVariableCount = previous.Variables?.Ids.Count ?? 0;
            var currentVariableCount = current.Variables?.Ids.Count ?? 0;
            for (var i = 0; i < Math.Min(previousVariableCount, currentVariableCount); ++i)
            {
                if (previous.Variables.LowerBounds[i] != current.Variables.LowerBounds[i])
                {
                    update.VariableUpdates.LowerBounds.Ids.Add(current.Variables.Ids[i]);
                    update.VariableUpdates.LowerBounds.Values.Add(current.Variables.LowerBounds[i]);
                }
                if (previous.Variables.UpperBounds[i] != current.Variables.UpperBounds[i])
                {
                    update.VariableUpdates.UpperBounds.Ids.Add(current.Variables.Ids[i]);
                    update.VariableUpdates.UpperBounds.Values.Add(current.Variables.UpperBounds[i]);
                }
                if (previous.Variables.Integers[i] != current.Variables.Integers[i])
                {
                    update.VariableUpdates.Integers.Ids.Add(current.Variables.Ids[i]);
                    update.VariableUpdates.Integers.Values.Add(current.Variables.Integers[i]);
                }
            }
            for (var i = previousVariableCount; i < currentVariableCount; ++i)
            {
                update.NewVariables.Ids.Add(current.Variables.Ids[i]);
                update.NewVariables.LowerBounds.Add(current.Variables.LowerBounds[i]);
                update.NewVariables.UpperBounds.Add(current.Variables.UpperBounds[i]);
                update.NewVariables.Integers.Add(current.Variables.Integers[i]);
                update.NewVariables.Names.Add(current.Variables.Names[i]);
            }

            var previousConstraintCount = previous.LinearConstraints?.Ids.Count ?? 0;
            var currentConstraintCount = current.LinearConstraints?.Ids.Count ?? 0;
            for (var i = 0; i < Math.Min(previousConstraintCount, currentConstraintCount); ++i)
            {
                if (previous.LinearConstraints.LowerBounds[i] != current.LinearConstraints.LowerBounds[i])
                {
                    update.LinearConstraintUpdates.LowerBounds.Ids.Add(current.LinearConstraints.Ids[i]);
                    update.LinearConstraintUpdates.LowerBounds.Values.Add(current.LinearConstraints.LowerBounds[i]);
                }
                if (previous.LinearConstraints.UpperBounds[i] != current.LinearConstraints.UpperBounds[i])
                {
                    update.LinearConstraintUpdates.UpperBounds.Ids.Add(current.LinearConstraints.Ids[i]);
                    update.LinearConstraintUpdates.UpperBounds.Values.Add(current.LinearConstraints.UpperBounds[i]);
                }
            }
            for (var i = previousConstraintCount; i < currentConstraintCount; ++i)
            {
                update.NewLinearConstraints.Ids.Add(current.LinearConstraints.Ids[i]);
                update.NewLinearConstraints.LowerBounds.Add(current.LinearConstraints.LowerBounds[i]);
                update.NewLinearConstraints.UpperBounds.Add(current.LinearConstraints.UpperBounds[i]);
                update.NewLinearConstraints.Names.Add(current.LinearConstraints.Names[i]);
            }

            if (previous.Objective.Maximize != current.Objective.Maximize)
            {
                update.ObjectiveUpdates.DirectionUpdate = current.Objective.Maximize;
            }
            if (previous.Objective.Offset != current.Objective.Offset)
            {
                update.ObjectiveUpdates.OffsetUpdate = current.Objective.Offset;
            }

            AddSparseVectorDiff(previous.Objective.LinearCoefficients, current.Objective.LinearCoefficients,
                                update.ObjectiveUpdates.LinearCoefficients);
            AddSparseMatrixDiff(previous.LinearConstraintMatrix, current.LinearConstraintMatrix,
                                update.LinearConstraintMatrixUpdates);
            return update;
        }

        internal string GetVariableName(long id) => _variables[checked((int)id)].Name;
        internal void SetVariableName(long id, string name) => _variables[checked((int)id)].Name = name ?? string.Empty;
        internal double GetVariableLowerBound(long id) => _variables[checked((int)id)].LowerBound;
        internal void SetVariableLowerBound(long id, double value) => _variables[checked((int)id)].LowerBound = value;
        internal double GetVariableUpperBound(long id) => _variables[checked((int)id)].UpperBound;
        internal void SetVariableUpperBound(long id, double value) => _variables[checked((int)id)].UpperBound = value;
        internal bool GetVariableIsInteger(long id) => _variables[checked((int)id)].IsInteger;
        internal void SetVariableIsInteger(long id, bool value) => _variables[checked((int)id)].IsInteger = value;

        internal string GetLinearConstraintName(long id) => _linearConstraints[checked((int)id)].Name;
        internal void SetLinearConstraintName(long id, string name) => _linearConstraints[checked((int)id)].Name = name ?? string.Empty;
        internal double GetLinearConstraintLowerBound(long id) => _linearConstraints[checked((int)id)].LowerBound;
        internal void SetLinearConstraintLowerBound(long id, double value) => _linearConstraints[checked((int)id)].LowerBound = value;
        internal double GetLinearConstraintUpperBound(long id) => _linearConstraints[checked((int)id)].UpperBound;
        internal void SetLinearConstraintUpperBound(long id, double value) => _linearConstraints[checked((int)id)].UpperBound = value;

        private void SetObjective(LinearExpr expression, bool maximize)
        {
            if (expression is null)
            {
                throw new ArgumentNullException(nameof(expression));
            }
            ValidateExpression(expression);
            _maximize = maximize;
            _objectiveOffset = expression.Offset;
            _objectiveCoefficients.Clear();
            foreach (var pair in expression.Coefficients.Where(p => p.Value != 0.0))
            {
                _objectiveCoefficients[pair.Key.Id] = pair.Value;
            }
        }

        private void ValidateExpression(LinearExpr expression)
        {
            foreach (var variable in expression.Coefficients.Keys)
            {
                if (!ReferenceEquals(variable.Model, this))
                {
                    throw new ArgumentException("Expression contains a variable from a different model.", nameof(expression));
                }
            }
        }

        private static void AddSparseVectorDiff(SparseDoubleVectorProto previous,
                                                SparseDoubleVectorProto current,
                                                SparseDoubleVectorProto updates)
        {
            var previousMap = previous.Ids.Zip(previous.Values, (id, value) => new KeyValuePair<long, double>(id, value))
                                          .ToDictionary(pair => pair.Key, pair => pair.Value);
            var currentMap = current.Ids.Zip(current.Values, (id, value) => new KeyValuePair<long, double>(id, value))
                                        .ToDictionary(pair => pair.Key, pair => pair.Value);
            foreach (var id in previousMap.Keys.Union(currentMap.Keys).OrderBy(id => id))
            {
                previousMap.TryGetValue(id, out var oldValue);
                currentMap.TryGetValue(id, out var newValue);
                if (previousMap.ContainsKey(id) && currentMap.ContainsKey(id) && oldValue == newValue)
                {
                    continue;
                }
                updates.Ids.Add(id);
                updates.Values.Add(currentMap.ContainsKey(id) ? newValue : 0.0);
            }
        }

        private static void AddSparseMatrixDiff(SparseDoubleMatrixProto previous,
                                                SparseDoubleMatrixProto current,
                                                SparseDoubleMatrixProto updates)
        {
            var previousMap = ToSparseMatrixMap(previous);
            var currentMap = ToSparseMatrixMap(current);
            foreach (var key in previousMap.Keys.Union(currentMap.Keys).OrderBy(pair => pair.row).ThenBy(pair => pair.col))
            {
                previousMap.TryGetValue(key, out var oldValue);
                currentMap.TryGetValue(key, out var newValue);
                if (previousMap.ContainsKey(key) && currentMap.ContainsKey(key) && oldValue == newValue)
                {
                    continue;
                }
                updates.RowIds.Add(key.row);
                updates.ColumnIds.Add(key.col);
                updates.Coefficients.Add(currentMap.ContainsKey(key) ? newValue : 0.0);
            }
        }

        private static Dictionary<(long row, long col), double> ToSparseMatrixMap(SparseDoubleMatrixProto matrix)
        {
            var result = new Dictionary<(long row, long col), double>();
            for (var i = 0; i < matrix.RowIds.Count; ++i)
            {
                result[(matrix.RowIds[i], matrix.ColumnIds[i])] = matrix.Coefficients[i];
            }
            return result;
        }
    }
}
