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

#include "ortools/math_opt/core/c_api/solver.h"

#include <stddef.h>

#include <cstdlib>
#include <cstring>
#include <ios>
#include <limits>
#include <memory>
#include <string>
#include <utility>

#include "absl/log/check.h"
#include "absl/status/status.h"
#include "absl/status/statusor.h"
#include "absl/strings/str_cat.h"
#include "ortools/base/status_builder.h"
#include "ortools/base/status_macros.h"
#include "ortools/math_opt/core/solver.h"
#include "ortools/math_opt/model_parameters.pb.h"
#include "ortools/math_opt/model.pb.h"
#include "ortools/math_opt/model_update.pb.h"
#include "ortools/math_opt/parameters.pb.h"
#include "ortools/math_opt/result.pb.h"
#include "ortools/util/solve_interrupter.h"

struct MathOptInterrupter {
  operations_research::SolveInterrupter cpp_interrupter;
};

struct MathOptSolver {
  std::unique_ptr<operations_research::math_opt::Solver> cpp_solver;
};

namespace operations_research::math_opt {
namespace {

absl::Status ValidateBytes(const void* bytes, const size_t size,
                           const char* const argument_name) {
  if (bytes == nullptr && size != 0) {
    return absl::InvalidArgumentError(
        absl::StrCat(argument_name, " cannot be null unless size is zero"));
  }
  if (size > std::numeric_limits<int>::max()) {
    return util::InvalidArgumentErrorBuilder()
           << argument_name << "_size must be at most max int, was: " << size;
  }
  return absl::OkStatus();
}

template <typename Proto>
absl::Status ParseOptionalProto(const void* bytes, const size_t size,
                                const char* const argument_name,
                                Proto& out) {
  RETURN_IF_ERROR(ValidateBytes(bytes, size, argument_name));
  if (size == 0) {
    out.Clear();
    return absl::OkStatus();
  }
  if (!out.ParseFromArray(bytes, static_cast<int>(size))) {
    return absl::InvalidArgumentError(
        absl::StrCat("bad ", argument_name, " proto"));
  }
  return absl::OkStatus();
}

absl::Status SetStatusMessage(const absl::Status& status, char** status_msg) {
  if (status_msg == nullptr) {
    return absl::OkStatus();
  }
  const size_t num_bytes = status.message().size() + 1;
  *status_msg = static_cast<char*>(malloc(num_bytes));
  std::memcpy(*status_msg, status.message().data(), num_bytes);
  return absl::OkStatus();
}

// Returns a serialized SolveResultProto and its size. The caller is responsible
// for freeing the result.
absl::StatusOr<std::pair<void*, size_t>> SolveImpl(
    const void* model_bytes, const size_t model_size, const int solver_type,
    const void* initializer_bytes, const size_t initializer_size,
    const void* parameters_bytes, const size_t parameters_size,
    const void* model_parameters_bytes, const size_t model_parameters_size,
    MathOptInterrupter* const interrupter, const bool build_result) {
  ModelProto model;
  RETURN_IF_ERROR(ParseOptionalProto(model_bytes, model_size, "model", model));
  SolverInitializerProto initializer;
  RETURN_IF_ERROR(ParseOptionalProto(initializer_bytes, initializer_size,
                                     "initializer", initializer));
  SolveParametersProto parameters;
  RETURN_IF_ERROR(ParseOptionalProto(parameters_bytes, parameters_size,
                                     "parameters", parameters));
  ModelSolveParametersProto model_parameters;
  RETURN_IF_ERROR(ParseOptionalProto(model_parameters_bytes,
                                     model_parameters_size, "model_parameters",
                                     model_parameters));
  Solver::InitArgs init_args;
  init_args.streamable = std::move(initializer);
  Solver::SolveArgs solve_args;
  solve_args.parameters = std::move(parameters);
  solve_args.model_parameters = std::move(model_parameters);
  if (interrupter != nullptr) {
    solve_args.interrupter = &interrupter->cpp_interrupter;
  }
  ASSIGN_OR_RETURN(const SolveResultProto result,
                   Solver::NonIncrementalSolve(
                       model, static_cast<SolverTypeProto>(solver_type),
                       init_args, solve_args));
  const size_t result_size_bytes = result.ByteSizeLong();
  if (result_size_bytes > std::numeric_limits<int>::max()) {
    return util::InvalidArgumentErrorBuilder()
           << "cannot serialize a SolveResultProto with more than INT_MAX = "
           << std::numeric_limits<int>::max() << "(0x" << std::hex
           << std::numeric_limits<int>::max() << std::dec
           << ") bytes, but solve result proto needed " << result_size_bytes
           << " bytes in binary format";
  }
  void* result_bin = nullptr;
  if (build_result) {
    result_bin = malloc(result_size_bytes);
    // For current implementation, only fails on proto3 when the size is bigger
    // than 2 gigs.
    const bool serialize_ok = result.SerializeToArray(
        result_bin, static_cast<int>(result_size_bytes));
    if (!serialize_ok) {
      free(result_bin);
      return absl::InternalError("fail to serialize SolveResultProto");
    }
  }
  return std::make_pair(result_bin, result_size_bytes);
}

absl::StatusOr<std::unique_ptr<Solver>> NewSolverImpl(
    const void* model_bytes, const size_t model_size, const int solver_type,
    const void* initializer_bytes, const size_t initializer_size) {
  ModelProto model;
  RETURN_IF_ERROR(ParseOptionalProto(model_bytes, model_size, "model", model));
  SolverInitializerProto initializer;
  RETURN_IF_ERROR(ParseOptionalProto(initializer_bytes, initializer_size,
                                     "initializer", initializer));
  Solver::InitArgs init_args;
  init_args.streamable = std::move(initializer);
  return Solver::New(static_cast<SolverTypeProto>(solver_type), model,
                     init_args);
}

absl::StatusOr<std::pair<void*, size_t>> SolverSolveImpl(
    MathOptSolver* const solver, const void* parameters_bytes,
    const size_t parameters_size, const void* model_parameters_bytes,
    const size_t model_parameters_size, MathOptInterrupter* const interrupter,
    const bool build_result) {
  if (solver == nullptr || solver->cpp_solver == nullptr) {
    return absl::InvalidArgumentError("solver must not be null");
  }
  SolveParametersProto parameters;
  RETURN_IF_ERROR(ParseOptionalProto(parameters_bytes, parameters_size,
                                     "parameters", parameters));
  ModelSolveParametersProto model_parameters;
  RETURN_IF_ERROR(ParseOptionalProto(model_parameters_bytes,
                                     model_parameters_size, "model_parameters",
                                     model_parameters));

  Solver::SolveArgs solve_args;
  solve_args.parameters = std::move(parameters);
  solve_args.model_parameters = std::move(model_parameters);
  if (interrupter != nullptr) {
    solve_args.interrupter = &interrupter->cpp_interrupter;
  }
  ASSIGN_OR_RETURN(const SolveResultProto result,
                   solver->cpp_solver->Solve(solve_args));

  const size_t result_size_bytes = result.ByteSizeLong();
  if (result_size_bytes > std::numeric_limits<int>::max()) {
    return util::InvalidArgumentErrorBuilder()
           << "cannot serialize a SolveResultProto with more than INT_MAX = "
           << std::numeric_limits<int>::max() << "(0x" << std::hex
           << std::numeric_limits<int>::max() << std::dec
           << ") bytes, but solve result proto needed " << result_size_bytes
           << " bytes in binary format";
  }
  void* result_bin = nullptr;
  if (build_result) {
    result_bin = malloc(result_size_bytes);
    const bool serialize_ok = result.SerializeToArray(
        result_bin, static_cast<int>(result_size_bytes));
    if (!serialize_ok) {
      free(result_bin);
      return absl::InternalError("fail to serialize SolveResultProto");
    }
  }
  return std::make_pair(result_bin, result_size_bytes);
}

absl::StatusOr<bool> SolverUpdateImpl(MathOptSolver* const solver,
                                      const void* model_update_bytes,
                                      const size_t model_update_size) {
  if (solver == nullptr || solver->cpp_solver == nullptr) {
    return absl::InvalidArgumentError("solver must not be null");
  }
  ModelUpdateProto model_update;
  RETURN_IF_ERROR(ParseOptionalProto(model_update_bytes, model_update_size,
                                     "model_update", model_update));
  return solver->cpp_solver->Update(std::move(model_update));
}

}  // namespace
}  // namespace operations_research::math_opt

MathOptInterrupter* MathOptNewInterrupter() { return new MathOptInterrupter(); }

void MathOptFreeInterrupter(MathOptInterrupter* interrupter) {
  delete interrupter;
}

void MathOptInterrupt(MathOptInterrupter* interrupter) {
  CHECK(interrupter != nullptr);
  interrupter->cpp_interrupter.Interrupt();
}
int MathOptIsInterrupted(const MathOptInterrupter* interrupter) {
  CHECK(interrupter != nullptr);
  return static_cast<int>(interrupter->cpp_interrupter.IsInterrupted());
}

int MathOptSolve(const void* model, const size_t model_size,
                 const int solver_type, MathOptInterrupter* const interrupter,
                 void** solve_result, size_t* solve_result_size,
                 char** status_msg) {
  return MathOptSolveWithParameters(model, model_size, solver_type,
                                    /*initializer=*/nullptr,
                                    /*initializer_size=*/0,
                                    /*parameters=*/nullptr,
                                    /*parameters_size=*/0,
                                    /*model_parameters=*/nullptr,
                                    /*model_parameters_size=*/0, interrupter,
                                    solve_result, solve_result_size,
                                    status_msg);
}

int MathOptSolveWithParameters(
    const void* model, const size_t model_size, const int solver_type,
    const void* initializer, const size_t initializer_size,
    const void* parameters, const size_t parameters_size,
    const void* model_parameters, const size_t model_parameters_size,
    MathOptInterrupter* const interrupter, void** solve_result,
    size_t* solve_result_size, char** status_msg) {
  const absl::StatusOr<std::pair<void*, size_t>> result =
      operations_research::math_opt::SolveImpl(
          model, model_size, solver_type, initializer, initializer_size,
          parameters, parameters_size, model_parameters,
          model_parameters_size, interrupter,
          /*build_result=*/solve_result != nullptr);
  if (result.ok()) {
    if (solve_result_size != nullptr) {
      *solve_result_size = result->second;
    }
    if (solve_result != nullptr) {
      *solve_result = result->first;
    }
    if (status_msg != nullptr) {
      *status_msg = nullptr;
    }
    return 0;
  }
  (void)operations_research::math_opt::SetStatusMessage(result.status(),
                                                        status_msg);
  if (solve_result != nullptr) {
    *solve_result = nullptr;
  }
  if (solve_result_size != nullptr) {
    *solve_result_size = 0;
  }
  return result.status().raw_code();
}

int MathOptNewSolver(const void* model, const size_t model_size,
                     const int solver_type, const void* initializer,
                     const size_t initializer_size, MathOptSolver** solver,
                     char** status_msg) {
  if (solver != nullptr) {
    *solver = nullptr;
  }
  absl::StatusOr<std::unique_ptr<operations_research::math_opt::Solver>>
      cpp_solver = operations_research::math_opt::NewSolverImpl(
          model, model_size, solver_type, initializer, initializer_size);
  if (!cpp_solver.ok()) {
    (void)operations_research::math_opt::SetStatusMessage(
        cpp_solver.status(), status_msg);
    return cpp_solver.status().raw_code();
  }
  if (solver == nullptr) {
    return static_cast<int>(absl::StatusCode::kInvalidArgument);
  }
  auto* const new_solver = new MathOptSolver();
  new_solver->cpp_solver = std::move(cpp_solver).value();
  *solver = new_solver;
  if (status_msg != nullptr) {
    *status_msg = nullptr;
  }
  return 0;
}

void MathOptFreeSolver(MathOptSolver* solver) { delete solver; }

int MathOptSolverSolve(MathOptSolver* solver, const void* parameters,
                       const size_t parameters_size,
                       const void* model_parameters,
                       const size_t model_parameters_size,
                       MathOptInterrupter* const interrupter,
                       void** solve_result, size_t* solve_result_size,
                       char** status_msg) {
  const absl::StatusOr<std::pair<void*, size_t>> result =
      operations_research::math_opt::SolverSolveImpl(
          solver, parameters, parameters_size, model_parameters,
          model_parameters_size, interrupter,
          /*build_result=*/solve_result != nullptr);
  if (result.ok()) {
    if (solve_result_size != nullptr) {
      *solve_result_size = result->second;
    }
    if (solve_result != nullptr) {
      *solve_result = result->first;
    }
    if (status_msg != nullptr) {
      *status_msg = nullptr;
    }
    return 0;
  }
  (void)operations_research::math_opt::SetStatusMessage(result.status(),
                                                        status_msg);
  if (solve_result != nullptr) {
    *solve_result = nullptr;
  }
  if (solve_result_size != nullptr) {
    *solve_result_size = 0;
  }
  return result.status().raw_code();
}

int MathOptSolverUpdate(MathOptSolver* solver, const void* model_update,
                        const size_t model_update_size, int* did_update,
                        char** status_msg) {
  if (did_update != nullptr) {
    *did_update = 0;
  }
  const absl::StatusOr<bool> updated =
      operations_research::math_opt::SolverUpdateImpl(
          solver, model_update, model_update_size);
  if (!updated.ok()) {
    (void)operations_research::math_opt::SetStatusMessage(updated.status(),
                                                          status_msg);
    return updated.status().raw_code();
  }
  if (did_update != nullptr) {
    *did_update = *updated ? 1 : 0;
  }
  if (status_msg != nullptr) {
    *status_msg = nullptr;
  }
  return 0;
}

void MathOptFree(void* ptr) { free(ptr); }
