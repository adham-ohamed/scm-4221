pipeline {
    agent any

    options {
        disableConcurrentBuilds()
    }

    stages {
        stage('Build, Test and Deploy') {
            steps {
                powershell './build-test-deploy.ps1'
            }
        }
    }

    post {
        always {
            archiveArtifacts artifacts: 'logs/*.txt',
                allowEmptyArchive: true
        }
    }
}
