import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiFetch } from '@/lib/api/client'
import type { MyPayslip, PayrollMonth } from '@/lib/api/types'

export const payrollKeys = {
  all: ['payroll'] as const,
  month: (month: string) => ['payroll', 'month', month] as const,
  mine: (year: number) => ['payroll', 'mine', year] as const,
}

/** A month: the locked snapshot, or the draft worked out live (so always fresh). */
export const usePayrollMonth = (month: string) => useQuery({
  queryKey: payrollKeys.month(month),
  queryFn: () => apiFetch<PayrollMonth>(`/api/payroll/month?month=${month}`),
  placeholderData: keepPreviousData,
  staleTime: 0,
})

export const useMyPayslips = (year: number) => useQuery({
  queryKey: payrollKeys.mine(year),
  queryFn: () => apiFetch<MyPayslip[]>(`/api/payroll/mine?year=${year}`),
  placeholderData: keepPreviousData,
})

/** `inlineError`: the mutation runs inside a dialog that shows the error itself. */
function usePayrollMutation<TVariables, TResult>(request: (variables: TVariables) => Promise<TResult>, inlineError = true) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: request,
    onSettled: () => void queryClient.invalidateQueries({ queryKey: payrollKeys.all }),
    meta: { inlineError },
  })
}

export const useLockPayroll = () =>
  usePayrollMutation((month: string) => apiFetch<string>('/api/payroll/lock', { method: 'POST', body: { month } }))

export const useCancelPayroll = () =>
  usePayrollMutation(({ id, reason }: { id: string; reason: string }) =>
    apiFetch<void>(`/api/payroll/${id}/cancel`, { method: 'POST', body: { reason } }))

export const usePayPayslip = () =>
  usePayrollMutation(({ payrollId, payslipId }: { payrollId: string; payslipId: string }) =>
    apiFetch<void>(`/api/payroll/${payrollId}/payslips/${payslipId}/pay`, { method: 'POST' }))

export const usePayAll = () =>
  usePayrollMutation((payrollId: string) => apiFetch<number>(`/api/payroll/${payrollId}/pay-all`, { method: 'POST' }), false)
