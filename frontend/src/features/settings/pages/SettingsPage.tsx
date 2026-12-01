import { useRef, useState } from 'react'
import { PageHeader } from '@/components/cenvo/PageHeader'
import { Button } from '@/components/ui/Button'
import { FormError } from '@/components/ui/FormError'
import { TextField } from '@/components/ui/TextField'
import { toast } from '@/components/ui/toastStore'
import type { AppSettings } from '@/lib/api/types'
import { useAppSettings, useRemoveLogo, useSaveAppSettings, useUploadLogo } from '@/lib/appSettings'
import { BankAccountForm } from '../components/BankAccountForm'

/** Owner: chain-wide brand (name + logo shown in the header, browser tab and login screen). */
export function SettingsPage() {
  const settings = useAppSettings()
  return (
    <div className="flex flex-col gap-6">
      <PageHeader title="Thiết lập" description="Áp dụng cho toàn chuỗi, mọi chi nhánh." />
      {settings.isPending && <p className="text-ink-muted">Đang tải thiết lập…</p>}
      {settings.isError && <FormError message={settings.error.message} />}
      {settings.data && <AppNameForm key={settings.data.appName} settings={settings.data} />}
      {settings.data && <LogoForm settings={settings.data} />}
      <BankAccountForm />
    </div>
  )
}

const ACCEPTED_LOGO_TYPES = 'image/png,image/jpeg,image/webp'

function LogoForm({ settings }: { settings: AppSettings }) {
  const upload = useUploadLogo()
  const remove = useRemoveLogo()
  const inputRef = useRef<HTMLInputElement>(null)
  const error = upload.error?.message ?? remove.error?.message

  function handleFile(event: React.ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = '' // picking the same file again still fires onChange
    if (file) upload.mutate(file, { onSuccess: () => toast.success('Đã đổi logo') })
  }

  return (
    <section className="flex max-w-xl flex-col gap-4 rounded-(--radius-panel) bg-surface p-6">
      <div>
        <h2 className="font-display text-lg font-semibold">Logo</h2>
        <p className="text-ink-muted">
          Ảnh PNG, JPG hoặc WebP, nên là ảnh vuông nền trong suốt. Ảnh lớn được tự thu nhỏ; tối đa {settings.maxLogoBytes / 1024} KB.
        </p>
      </div>
      <div className="flex items-center gap-4">
        <div className="flex size-20 shrink-0 items-center justify-center rounded-(--radius-control) border border-line bg-concrete">
          {settings.logoUrl
            ? <img src={settings.logoUrl} alt="Logo hiện tại" className="max-h-16 max-w-16 object-contain" />
            : <span className="text-caption text-ink-muted">Mặc định</span>}
        </div>
        <div className="flex flex-wrap gap-3">
          <input ref={inputRef} type="file" accept={ACCEPTED_LOGO_TYPES} hidden onChange={handleFile} />
          <Button type="button" busy={upload.isPending} onClick={() => inputRef.current?.click()}>
            {settings.logoUrl ? 'Đổi logo' : 'Tải logo lên'}
          </Button>
          {settings.logoUrl && (
            <Button type="button" variant="secondary" busy={remove.isPending}
              onClick={() => remove.mutate(undefined, { onSuccess: () => toast.success('Đã dùng lại logo mặc định') })}>
              Dùng logo mặc định
            </Button>
          )}
        </div>
      </div>
      <FormError message={error} />
    </section>
  )
}

function AppNameForm({ settings }: { settings: AppSettings }) {
  const save = useSaveAppSettings()
  const [name, setName] = useState(settings.appName)
  const unchanged = name.trim() === settings.appName

  function handleSubmit(event: React.SyntheticEvent<HTMLFormElement>) {
    event.preventDefault()
    save.mutate({ appName: name.trim() }, { onSuccess: () => toast.success('Đã đổi tên ứng dụng') })
  }

  return (
    <form onSubmit={handleSubmit} className="flex max-w-xl flex-col gap-4 rounded-(--radius-panel) bg-surface p-6">
      <div>
        <h2 className="font-display text-lg font-semibold">Tên ứng dụng</h2>
        <p className="text-ink-muted">Hiện cạnh logo, ở tab trình duyệt và màn đăng nhập.</p>
      </div>
      <TextField label="Tên hiển thị" value={name} maxLength={settings.maxAppNameLength} required
        onChange={(event) => setName(event.target.value)} />
      <FormError message={save.error?.message} />
      <div className="flex justify-end">
        <Button type="submit" busy={save.isPending} disabled={unchanged || name.trim() === ''}>Lưu tên</Button>
      </div>
    </form>
  )
}
