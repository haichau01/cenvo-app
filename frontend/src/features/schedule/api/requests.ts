import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type { Availability, AvailabilityInput, Colleague, MyRequests, OpenShift, PendingRequests } from '@/lib/api/types'
import { scheduleKeys } from './schedule'

export const requestKeys = {
  mine: ['schedule', 'requests', 'mine'] as const,
  openShifts: ['schedule', 'requests', 'open-shifts'] as const,
  pending: ['schedule', 'requests', 'pending'] as const,
  candidates: (assignmentId: string) => ['schedule', 'requests', 'candidates', assignmentId] as const,
  availability: (from: string, to: string) => ['schedule', 'requests', 'availability', from, to] as const,
}

export const useMyRequests = () =>
  useQuery({ queryKey: requestKeys.mine, queryFn: () => apiFetch<MyRequests>('/api/schedule/requests/mine') })

export const useOpenShifts = () =>
  useQuery({ queryKey: requestKeys.openShifts, queryFn: () => apiFetch<OpenShift[]>('/api/schedule/open-shifts') })

export const useSwapCandidates = (assignmentId: string) => useQuery({
  queryKey: requestKeys.candidates(assignmentId),
  queryFn: () => apiFetch<Colleague[]>(`/api/schedule/swaps/candidates?assignmentId=${assignmentId}`),
})

export const usePendingRequests = () =>
  useQuery({ queryKey: requestKeys.pending, queryFn: () => apiFetch<PendingRequests>('/api/schedule/requests/pending'), staleTime: 0 })

export const useBranchAvailability = (from: string, to: string) => useQuery({
  queryKey: requestKeys.availability(from, to),
  queryFn: () => apiFetch<Availability[]>(`/api/schedule/availability?from=${from}&to=${to}`),
})

/** Every request changes shifts or lists somewhere: refresh the whole schedule module. */
function useRequestMutation<TVariables, TResult>(request: (variables: TVariables) => Promise<TResult>, inlineError = true) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: request,
    onSettled: () => void queryClient.invalidateQueries({ queryKey: scheduleKeys.all }),
    meta: { inlineError },
  })
}

const post = <T = void>(path: string, body?: unknown) => apiFetch<T>(path, { method: 'POST', body })

export type RequestKind = 'claims' | 'swaps' | 'leaves'

export const useClaimShift = () =>
  useRequestMutation((input: { shiftTemplateId: string; date: string }) => post<string>('/api/schedule/claims', input), false)

export const useProposeSwap = () =>
  useRequestMutation((input: { assignmentId: string; toEmployeeId: string; toAssignmentId: string | null; note: string }) =>
    post<string>('/api/schedule/swaps', input))

export const useRequestLeave = () =>
  useRequestMutation((input: { assignmentIds: string[]; reason: string }) => post<string[]>('/api/schedule/leaves', input))

/** Staff answers: withdraw their own request, accept or decline a colleague's swap. */
export const useAnswerRequest = () =>
  useRequestMutation(({ kind, id, action }: { kind: RequestKind; id: string; action: 'withdraw' | 'accept' | 'decline' }) =>
    post(`/api/schedule/${kind}/${id}/${action}`), false)

/** Manager decisions; a rejection needs a reason. */
export const useDecideRequest = () =>
  useRequestMutation(({ kind, id, approve, reason }: { kind: RequestKind; id: string; approve: boolean; reason?: string }) =>
    post(`/api/schedule/${kind}/${id}/${approve ? 'approve' : 'reject'}`, approve ? undefined : { reason }))

export const useSetAvailability = () =>
  useRequestMutation((input: AvailabilityInput) => apiFetch<void>('/api/schedule/availability/mine', { method: 'PUT', body: input }), false)

export const useClearAvailability = () =>
  useRequestMutation((date: string) => apiFetch<void>(`/api/schedule/availability/mine?date=${date}`, { method: 'DELETE' }), false)
