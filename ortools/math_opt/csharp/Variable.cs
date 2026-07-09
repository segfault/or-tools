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
    public sealed class Variable : IEquatable<Variable>
    {
        internal Variable(Model model, long id)
        {
            Model = model;
            Id = id;
        }

        internal Model Model { get; }

        public long Id { get; }

        public string Name
        {
            get => Model.GetVariableName(Id);
            set => Model.SetVariableName(Id, value);
        }

        public double LowerBound
        {
            get => Model.GetVariableLowerBound(Id);
            set => Model.SetVariableLowerBound(Id, value);
        }

        public double UpperBound
        {
            get => Model.GetVariableUpperBound(Id);
            set => Model.SetVariableUpperBound(Id, value);
        }

        public bool IsInteger
        {
            get => Model.GetVariableIsInteger(Id);
            set => Model.SetVariableIsInteger(Id, value);
        }

        public bool Equals(Variable other)
        {
            return other != null && ReferenceEquals(Model, other.Model) && Id == other.Id;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as Variable);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Model, Id);
        }

        public override string ToString()
        {
            return string.IsNullOrEmpty(Name) ? $"x{Id}" : Name;
        }

        public static implicit operator LinearExpr(Variable variable)
        {
            return LinearExpr.FromVariable(variable);
        }

        public static LinearExpr operator *(double coefficient, Variable variable)
        {
            return LinearExpr.FromVariable(variable, coefficient);
        }

        public static LinearExpr operator *(Variable variable, double coefficient)
        {
            return LinearExpr.FromVariable(variable, coefficient);
        }

        public static LinearExpr operator +(Variable left, Variable right)
        {
            return LinearExpr.FromVariable(left) + LinearExpr.FromVariable(right);
        }

        public static LinearExpr operator +(Variable variable, double constant)
        {
            return LinearExpr.FromVariable(variable) + constant;
        }

        public static LinearExpr operator +(double constant, Variable variable)
        {
            return LinearExpr.FromVariable(variable) + constant;
        }

        public static LinearExpr operator -(Variable left, Variable right)
        {
            return LinearExpr.FromVariable(left) - LinearExpr.FromVariable(right);
        }

        public static LinearExpr operator -(Variable variable, double constant)
        {
            return LinearExpr.FromVariable(variable) - constant;
        }

        public static LinearExpr operator -(double constant, Variable variable)
        {
            return constant - LinearExpr.FromVariable(variable);
        }
    }
}
