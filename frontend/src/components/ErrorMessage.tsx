import { ApiError } from '../lib/api'

export default function ErrorMessage({ error }: { error: unknown }) {
  if (!error) return null

  const message = error instanceof ApiError ? error.message : 'Something went wrong.'
  const fieldErrors = error instanceof ApiError ? error.errors : undefined

  return (
    <div className="rounded-md border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800">
      <p className="font-medium">{message}</p>
      {fieldErrors && (
        <ul className="mt-1 list-inside list-disc">
          {Object.entries(fieldErrors).map(([field, messages]) =>
            messages.map((msg) => <li key={`${field}-${msg}`}>{msg}</li>),
          )}
        </ul>
      )}
    </div>
  )
}
