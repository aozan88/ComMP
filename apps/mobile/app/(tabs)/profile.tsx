import { unwrap, type Me } from '@commp/api-client';
import { router } from 'expo-router';
import { useState } from 'react';
import { Pressable, Text, View } from 'react-native';
import { useAuth } from '../../src/auth/AuthProvider';
import { api } from '../../src/client';
import { translateOptional } from '../../src/i18n';
import { locale, t, theme } from '../../src/product';
import { useLoad } from '../../src/useLoad';
import { Badge, Button, Card, ErrorText, Loading, LoadError, Muted, Screen, SectionTitle, Title } from '../../src/ui';

export default function Profile() {
  const { status } = useAuth();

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

  return <SignedInProfile />;
}

function SignedInProfile() {
  const { signOut } = useAuth();
  const me = useLoad((signal) => api.GET('/api/me', { signal }).then(unwrap));
  const [switching, setSwitching] = useState<string | null>(null);
  const [switchError, setSwitchError] = useState(false);

  if (me.state.kind === 'loading') {
    return (
      <Screen>
        <Loading />
      </Screen>
    );
  }

  if (me.state.kind === 'error') {
    return (
      <Screen>
        <LoadError onRetry={me.reload} />
        <Button label={t('auth.signOut')} variant="secondary" onPress={() => void signOut()} />
      </Screen>
    );
  }

  const data: Me = me.state.data;
  const switchTo = async (branchId: string) => {
    setSwitching(branchId);
    setSwitchError(false);
    try {
      me.setData(unwrap(await api.PUT('/api/me/context', { body: { branchId } })));
    } catch {
      setSwitchError(true);
    } finally {
      setSwitching(null);
    }
  };

  return (
    <Screen refreshing={false} onRefresh={me.reload}>
      <Title>{data.displayName}</Title>
      <Muted>
        {t('profile.contact')}: {data.loginContact}
      </Muted>

      <SectionTitle>{t('profile.relationships')}</SectionTitle>
      {data.relationships.map((r) => (
        <Card key={r.id}>
          <View style={{ flexDirection: 'row', gap: 8, alignItems: 'center', flexWrap: 'wrap' }}>
            <Badge label={translateOptional(locale, `relationship.${r.type}`, r.type)} />
            <Text style={{ fontSize: 16, fontWeight: '600', color: theme.colors.text }}>{r.unitName}</Text>
            <Muted>({translateOptional(locale, `state.${r.state}`, r.state)})</Muted>
          </View>
          {r.defaultBranchName && (
            <Muted>
              {t('profile.defaultBranch')}: {r.defaultBranchName}
            </Muted>
          )}
        </Card>
      ))}

      <SectionTitle>{t('profile.roles')}</SectionTitle>
      <Card>
        {data.roles.filter((r) => r.isActive).length === 0 ? (
          <Muted>{t('profile.noRoles')}</Muted>
        ) : (
          data.roles
            .filter((r) => r.isActive)
            .map((r) => (
              <View key={r.id} style={{ flexDirection: 'row', gap: 8, alignItems: 'center', flexWrap: 'wrap' }}>
                <Badge tone="accent" label={translateOptional(locale, `role.${r.role}`, r.role)} />
                <Muted>{r.scopeName}</Muted>
              </View>
            ))
        )}
      </Card>

      {data.authorizedBranches.length > 0 && (
        <>
          <SectionTitle>{data.authorizedBranches.length > 1 ? t('profile.switchBranch') : t('profile.activeBranch')}</SectionTitle>
          <Card>
            {data.authorizedBranches.map((b) => {
              const active = b.id === data.activeBranchId;
              return (
                <Pressable
                  key={b.id}
                  accessibilityRole="radio"
                  accessibilityState={{ checked: active, busy: switching === b.id }}
                  disabled={active || switching !== null}
                  onPress={() => void switchTo(b.id)}
                  style={{ paddingVertical: 10, flexDirection: 'row', justifyContent: 'space-between', minHeight: 44 }}
                >
                  <Text style={{ fontSize: 16, color: theme.colors.text, fontWeight: active ? '700' : '400' }}>
                    {active ? '● ' : '○ '}
                    {b.name}
                  </Text>
                  {b.isDefault && <Muted>{t('profile.defaultBranch')}</Muted>}
                </Pressable>
              );
            })}
            {switchError && <ErrorText>{t('common.error')}</ErrorText>}
          </Card>
        </>
      )}

      <Button label={t('auth.signOut')} variant="secondary" onPress={() => void signOut()} />
    </Screen>
  );
}
