FROM container-registry.oracle.com/database/free:latest

COPY --chown=oracle:oinstall --chmod=755 init_account.sh /opt/oracle/scripts/startup/01_init_account.sh
