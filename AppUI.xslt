<?xml version="1.0" encoding="UTF-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform" xmlns:frmwrk="Corel Framework Data" exclude-result-prefixes="frmwrk">
<xsl:output method="xml" encoding="UTF-8" indent="yes"/>
<frmwrk:uiconfig><frmwrk:applicationInfo userConfiguration="true"/></frmwrk:uiconfig>
<xsl:template match="node()|@*"><xsl:copy><xsl:apply-templates select="node()|@*"/></xsl:copy></xsl:template>
<xsl:template match="uiConfig/items"><xsl:copy><xsl:apply-templates select="node()|@*"/>
<itemData guid="5e3bc206-6983-4543-8f60-277e7e3ce687" type="checkButton" check="*Docker('50f16342-619f-4843-be20-39fbc067483d')" dynamicCategory="2cc24a3e-fe24-4708-9a74-9c75406eebcd" userCaption="larmPDF" noBmpOnMenu="true" enable="true"/>
<itemData guid="4be7da23-aec6-4591-b4a8-35fbc367c4c2" type="wpfhost" hostedType="Addons\larmPDF\larmPDF.Addon.dll,larmPDF.DockerUI" enable="true"/>
</xsl:copy></xsl:template>
<xsl:template match="uiConfig/dockers"><xsl:copy><xsl:apply-templates select="node()|@*"/>
<dockerData guid="50f16342-619f-4843-be20-39fbc067483d" userCaption="larmPDF" wantReturn="true" focusStyle="noThrow"><container><item dock="fill" margin="0,0,0,0" guidRef="4be7da23-aec6-4591-b4a8-35fbc367c4c2"/></container></dockerData>
</xsl:copy></xsl:template></xsl:stylesheet>