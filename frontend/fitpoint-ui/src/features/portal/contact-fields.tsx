import { Field } from '@/components/common/field';
import { Input } from '@/components/ui/input';
import { fieldErrors } from '@/services/api-client';
import type { ContactInfo } from '@/types/api';

const fields: { key: keyof ContactInfo; label: string }[] = [
  { key: 'legalName', label: 'Organisation' },
  { key: 'unit', label: 'Abteilung (optional)' },
  { key: 'address', label: 'Anschrift' },
  { key: 'phone', label: 'Telefon' },
  { key: 'email', label: 'E-Mail' },
];

export const emptyContact: ContactInfo = {
  legalName: null,
  unit: null,
  address: null,
  phone: null,
  email: null,
};

interface ContactFieldsProps {
  value: ContactInfo;
  error: unknown;
  onChange: (value: ContactInfo) => void;
}

/** Ansprechpartner eines Zustellpunkts. */
export function ContactFields({ value, error, onChange }: ContactFieldsProps) {
  return fields.map(({ key, label }) => (
    <Field
      key={key}
      label={label}
      htmlFor={`contact-${key}`}
      errors={fieldErrors(error, `contact.${key}`)}
    >
      <Input
        id={`contact-${key}`}
        value={value[key] ?? ''}
        onChange={(e) => onChange({ ...value, [key]: e.target.value || null })}
      />
    </Field>
  ));
}
