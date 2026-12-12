import { router } from 'expo-router';
import { useAuth } from '../../src/auth/AuthProvider';
import { t } from '../../src/product';
import { Button, Card, Loading, Muted, Screen } from '../../src/ui';

export default function Profile() {
  const { status, signOut } = useAuth();

  if (status === 'restoring') {
    return (
      <Screen>
        <Loading />
      </Screen>
    );
  }

  if (status === 'signedOut') {
    return (
      <Screen>
        <Card>
          <Muted>{t('auth.signInPrompt')}</Muted>
          <Button label={t('auth.title')} onPress={() => router.push('/sign-in')} />
        </Card>
      </Screen>
    );
  }

  return (
    <Screen>
      <Button label={t('auth.signOut')} variant="secondary" onPress={() => void signOut()} />
    </Screen>
  );
}
