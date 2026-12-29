import { useState } from 'react';
import type { ChangeEvent, FormEvent } from 'react';
import { ApiError } from '../../shared/api/client';
import { errorMessage } from '../../shared/errors';
import { Alert, Button, TextField } from '../../shared/ui/primitives';
import { flattenFieldErrors, type FieldErrors } from '../../shared/validation';
import { validateAsset, type AssetFormValues } from './assetValidation';

interface AssetFormProps {
  initialValues: AssetFormValues;
  submitLabel: string;
  onSubmit: (values: AssetFormValues) => Promise<void>;
  onCancel?: () => void;
}

export function AssetForm({ initialValues, submitLabel, onSubmit, onCancel }: AssetFormProps) {
  const [values, setValues] = useState(initialValues);
  const [errors, setErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  function update(field: keyof AssetFormValues) {
    return (event: ChangeEvent<HTMLInputElement>) => setValues({ ...values, [field]: event.target.value });
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) {
      return;
    }

    const validation = validateAsset(values);
    setErrors(validation);
    setFormError(null);
    if (Object.keys(validation).length > 0) {
      return;
    }

    setBusy(true);
    try {
      await onSubmit({
        inventoryCode: values.inventoryCode.trim(),
        name: values.name.trim(),
        category: values.category.trim(),
        serialNumber: values.serialNumber.trim(),
      });
    } catch (error) {
      if (error instanceof ApiError && error.code === 'INVENTORY_CODE_TAKEN') {
        setErrors({ inventoryCode: error.message });
      } else if (error instanceof ApiError && error.fields) {
        setErrors(flattenFieldErrors(error.fields));
      }
      setFormError(errorMessage(error));
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="space-y-5" noValidate onSubmit={handleSubmit}>
      {formError && <Alert tone="error">{formError}</Alert>}

      <div className="grid gap-5 sm:grid-cols-2">
        <TextField
          label="Code d'inventaire"
          name="inventoryCode"
          value={values.inventoryCode}
          hint="Unique dans votre espace, par exemple PC-0001."
          error={errors.inventoryCode}
          onChange={update('inventoryCode')}
        />
        <TextField
          label="Nom"
          name="name"
          value={values.name}
          error={errors.name}
          onChange={update('name')}
        />
        <TextField
          label="Catégorie"
          name="category"
          value={values.category}
          error={errors.category}
          onChange={update('category')}
        />
        <TextField
          label="Numéro de série"
          name="serialNumber"
          value={values.serialNumber}
          error={errors.serialNumber}
          onChange={update('serialNumber')}
        />
      </div>

      <div className="flex flex-wrap justify-end gap-3">
        {onCancel && (
          <Button variant="secondary" onClick={onCancel}>
            Annuler
          </Button>
        )}
        <Button type="submit" loading={busy}>
          {submitLabel}
        </Button>
      </div>
    </form>
  );
}
