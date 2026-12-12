import { router } from 'expo-router';
import { useState } from 'react';
import { AuthError } from '../src/auth/authApi';
import { useAuth } from '../src/auth/AuthProvider';
import * as WebBrowser from 'expo-web-browser';
import { demoInboxUrl, demoTools, t } from '../src/product';
import { Button, Card, ErrorText, Field, Muted, Screen } from '../src/ui';

type Step = { kind: 'contact' } | { kind: 'code'; contact: string };

function messageFor(error: unknown): string {
  if (error instanceof AuthError) {
    if (error.kind === 'invalid') return t('auth.invalidCode');
    if (error.kind === 'rateLimited') return t('auth.tooMany');
    return t('common.error');
  }
  return t('common.offline');
}

export default function SignIn() {
  const { requestCode, verifyCode, devCode } = useAuth();
  const [step, setStep] = useState<Step>({ kind: 'contact' });
  const [contact, setContact] = useState('');
  const [code, setCode] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const run = async (action: () => Promise<void>) => {
    setBusy(true);
    setError(null);
    try {
      await action();
    } catch (e) {
      setError(messageFor(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Screen>
      <Card>
        {step.kind === 'contact' ? (
          <>
            <Muted>{t('auth.intro')}</Muted>
            <Field
              label={t('auth.contact')}
              value={contact}
              onChangeText={setContact}
              autoCapitalize="none"
              autoComplete="email"
              keyboardType="email-address"
              textContentType="username"
              returnKeyType="send"
            />
            <Button
              label={t('auth.sendCode')}
              busy={busy}
              disabled={contact.trim().length < 5}
              onPress={() =>
                void run(async () => {
                  await requestCode(contact);
                  setStep({ kind: 'code', contact: contact.trim() });
                })
              }
            />
          </>
        ) : (
          <>
            <Muted>{t('auth.codeSent')}</Muted>
            <Field
              label={t('auth.code')}
              value={code}
              onChangeText={(v) => setCode(v.replace(/\D/g, ''))}
              keyboardType="number-pad"
              autoComplete="one-time-code"
              textContentType="oneTimeCode"
              maxLength={8}
            />
            <Button
              label={t('auth.verify')}
              busy={busy}
              disabled={code.length < 4}
              onPress={() =>
                void run(async () => {
                  await verifyCode(step.contact, code);
                  if (router.canGoBack()) router.back();
                  else router.replace('/');
                })
              }
            />
            {demoTools && (
              <Button
                label={t('auth.devFill')}
                variant="secondary"
                onPress={() => void devCode(step.contact).then((value) => value && setCode(value))}
              />
            )}
            {demoInboxUrl && (
              <Button label={t('auth.demoInbox')} variant="secondary" onPress={() => void WebBrowser.openBrowserAsync(demoInboxUrl!)} />
            )}
            <Button
              label={t('auth.changeContact')}
              variant="secondary"
              onPress={() => {
                setCode('');
                setError(null);
                setStep({ kind: 'contact' });
              }}
            />
          </>
        )}
        {error && <ErrorText>{error}</ErrorText>}
        {demoTools && <Muted>{t('auth.devHint')}</Muted>}
      </Card>
    </Screen>
  );
}
